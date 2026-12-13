using System.Reflection;
using System.IO;
using System.Diagnostics;
using gaseous_server.Classes;
using gaseous_server.Models;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Authentication;
using gaseous_server.Classes.Metadata;
using gaseous_server;
using gaseous_server.Classes.Plugins.MetadataProviders;

namespace gaseous_server
{
    public static class StartupInitializer
    {
        public static async Task RepairFirstRunStatusAsync()
        {
            if (Config.FirstRunStatus != "0")
            {
                return;
            }

            var db = new Database(Database.databaseType.MySql, Config.DatabaseConfiguration.ConnectionString);
            var administrators = await db.ExecuteCMDAsync(
                "SELECT 1 FROM Users INNER JOIN UserRoles ON Users.Id = UserRoles.UserId INNER JOIN Roles ON UserRoles.RoleId = Roles.Id WHERE Roles.Name = 'Admin' LIMIT 1;");
            if (administrators.Rows.Count > 0)
            {
                Config.SetSetting("FirstRunStatus", "1");
            }
        }

        public static async Task InitializeAsync(IServiceProvider services, CancellationToken stoppingToken)
        {
            try
            {
                Logging.WriteToDiskOnly = true;
                Logging.LogKey(Logging.LogType.Information, Logging.LogMessage.startup_starting_server, new string[] { Assembly.GetExecutingAssembly().GetName().Version?.ToString() ?? "" });

                // Wait for DB online
                var db = new Database(Database.databaseType.MySql, Config.DatabaseConfiguration.ConnectionStringNoDatabase);
                while (!stoppingToken.IsCancellationRequested)
                {
                    Logging.LogKey(Logging.LogType.Information, Logging.LogMessage.startup_waiting_for_database);
                    if (db.TestConnection()) break;
                    await Task.Delay(TimeSpan.FromSeconds(30), stoppingToken);
                }

                db = new Database(Database.databaseType.MySql, Config.DatabaseConfiguration.ConnectionString);

                // DB init and static data
                await db.InitDB();
                await Storage.CreateRelationsTables<HasheousClient.Models.Metadata.IGDB.Game>();
                await Storage.CreateRelationsTables<HasheousClient.Models.Metadata.IGDB.Platform>();
                await AgeRatings.PopulateAgeMapAsync();

                // Settings
                Config.InitSettings();
                Config.UpdateConfig();
                await GameLibrary.UpdateDefaultLibraryPathAsync();

                // API metadata source
                HasheousClient.WebApp.HttpHelper.BaseUri = Config.MetadataConfiguration.HasheousHost;

                // Storage cleanup
                if (Directory.Exists(Config.LibraryConfiguration.LibraryTempDirectory))
                    Directory.Delete(Config.LibraryConfiguration.LibraryTempDirectory, true);
                if (Directory.Exists(Config.LibraryConfiguration.LibraryUploadDirectory))
                    Directory.Delete(Config.LibraryConfiguration.LibraryUploadDirectory, true);

                // Delayed upgrade tasks
                var queueItem = new ProcessQueue.QueueProcessor.QueueItem(
                    ProcessQueue.QueueItemType.BackgroundDatabaseUpgrade,
                    1,
                    false,
                    true);
                queueItem.ForceExecute();
                ProcessQueue.QueueProcessor.QueueItems.Add(queueItem);

                // Roles and system setup
                using (var scope = services.CreateScope())
                {
                    var roleManager = scope.ServiceProvider.GetRequiredService<RoleStore>();
                    var roles = new[] { "Admin", "Gamer", "Player" };
                    foreach (var role in roles)
                    {
                        if (await roleManager.FindByNameAsync(role, CancellationToken.None) == null)
                        {
                            ApplicationRole applicationRole = new ApplicationRole();
                            applicationRole.Name = role;
                            applicationRole.NormalizedName = role.ToUpper();
                            await roleManager.CreateAsync(applicationRole, CancellationToken.None);
                        }
                    }
                }

                // Library and platform setup
                Config.LibraryConfiguration.InitLibrary();
                foreach (FileSignature.MetadataSources source in Enum.GetValues(typeof(FileSignature.MetadataSources)))
                {
                    await Platforms.GetPlatform(0, source);
                }
                await PlatformMapping.ExtractPlatformMap();
                Bios.MigrateToNewFolderStructure();

                // Repair stale counts before the server starts serving requests.
                Logging.LogKey(Logging.LogType.Information, Logging.LogMessage.startup_repairing_rom_counts);
                Stopwatch romCountRepairTimer = Stopwatch.StartNew();
                MetadataManagement metadataManagement = new MetadataManagement();
                metadataManagement.UpdateRomCounts();
                romCountRepairTimer.Stop();
                Logging.LogKey(Logging.LogType.Information, Logging.LogMessage.startup_rom_count_repair_complete, new string[] { romCountRepairTimer.Elapsed.ToString() });

                // Background tasks
                ProcessQueue.QueueProcessor.QueueItems.Add(new ProcessQueue.QueueProcessor.QueueItem(ProcessQueue.QueueItemType.SignatureIngestor));
                ProcessQueue.QueueProcessor.QueueItems.Add(new ProcessQueue.QueueProcessor.QueueItem(ProcessQueue.QueueItemType.TitleIngestor));
                ProcessQueue.QueueProcessor.QueueItems.Add(new ProcessQueue.QueueProcessor.QueueItem(ProcessQueue.QueueItemType.ImportQueueProcessor, 1, false));
                ProcessQueue.QueueProcessor.QueueItems.Add(new ProcessQueue.QueueProcessor.QueueItem(ProcessQueue.QueueItemType.MetadataRefresh));
                ProcessQueue.QueueProcessor.QueueItems.Add(new ProcessQueue.QueueProcessor.QueueItem(ProcessQueue.QueueItemType.OrganiseLibrary));
                ProcessQueue.QueueProcessor.QueueItems.Add(new ProcessQueue.QueueProcessor.QueueItem(ProcessQueue.QueueItemType.LibraryScan));

                // Maintenance tasks
                ProcessQueue.QueueProcessor.QueueItems.Add(new ProcessQueue.QueueProcessor.QueueItem(ProcessQueue.QueueItemType.DailyMaintainer));
                ProcessQueue.QueueProcessor.QueueItems.Add(new ProcessQueue.QueueProcessor.QueueItem(ProcessQueue.QueueItemType.WeeklyMaintainer));
                ProcessQueue.QueueProcessor.QueueItems.Add(new ProcessQueue.QueueProcessor.QueueItem(ProcessQueue.QueueItemType.TempCleanup));

                // enable the timer after all startup tasks have been queued to prevent any race conditions with the timer trying to execute tasks before they have been added to the queue
                Config.BackgroundTasksEnabled = true;

                Logging.WriteToDiskOnly = false;
                Logging.LogKey(Logging.LogType.Information, Logging.LogMessage.startup_initialization_complete);
            }
            catch (OperationCanceledException)
            {
                // Shutting down
            }
            catch (Exception ex)
            {
                Logging.LogKey(Logging.LogType.Critical, Logging.LogMessage.startup_initialization_failed, null, ex);
            }
        }
    }
}