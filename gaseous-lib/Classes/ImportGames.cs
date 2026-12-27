using System;
using System.Collections.Concurrent;
using System.Data;
using System.IO.Compression;
using System.Security.Authentication;
using System.Security.Policy;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using gaseous_server.Classes.Metadata;
using gaseous_server.Models;
using NuGet.Common;
using NuGet.LibraryModel;
using static gaseous_server.Classes.Metadata.Games;
using static gaseous_server.Classes.FileSignature;
using gaseous_server.Classes.Plugins.MetadataProviders.MetadataTypes;
using Mono.TextTemplating;
using System.Diagnostics;

namespace gaseous_server.Classes
{
    public class ImportGame : QueueItemStatus
    {
        private static HasheousClient.Models.SignatureModel.RomItem.SignatureSourceType[] SourcesThatAllowROMRename = new HasheousClient.Models.SignatureModel.RomItem.SignatureSourceType[]
        {
            HasheousClient.Models.SignatureModel.RomItem.SignatureSourceType.TOSEC,
            HasheousClient.Models.SignatureModel.RomItem.SignatureSourceType.NoIntros,
            HasheousClient.Models.SignatureModel.RomItem.SignatureSourceType.MAMEArcade,
            HasheousClient.Models.SignatureModel.RomItem.SignatureSourceType.MAMEMess,
            HasheousClient.Models.SignatureModel.RomItem.SignatureSourceType.WHDLoad,
            HasheousClient.Models.SignatureModel.RomItem.SignatureSourceType.RetroAchievements,
            HasheousClient.Models.SignatureModel.RomItem.SignatureSourceType.FBNeo,
            HasheousClient.Models.SignatureModel.RomItem.SignatureSourceType.Generic
        };

        public ImportGame()
        {

        }

        public ImportGame(object callingQueueItem)
        {
            CallingQueueItem = callingQueueItem;
        }

        /// <summary>
        /// List of import states
        /// </summary>
        private static readonly ConcurrentDictionary<Guid, ImportStateItem> _importStates = new ConcurrentDictionary<Guid, ImportStateItem>();

        /// <summary>
        /// Gets a read-only snapshot list of import state items.
        /// </summary>
        /// <remarks>
        /// This property returns cloned items so callers can safely read state without observing
        /// in-flight mutations from the import processing thread.
        /// </remarks>
        public static IReadOnlyList<ImportStateItem> ImportStates
        {
            get
            {
                return _importStates.Values.Where(x => x != null).Select(x => x.Clone()).ToList().AsReadOnly();
            }
        }

        /// <summary>
        /// Add an import state to the list
        /// </summary>
        /// <param name="SessionId">
        /// The session ID of the import
        /// </param>
        /// <param name="FileName">
        /// The name of the file being imported
        /// </param>
        /// <param name="Method">
        /// The method of import (ImportDirectory or WebUpload)
        /// </param>
        /// <param name="PlatformOverride">
        /// The platform override for the import
        /// </param>
        /// <param name="AdditionalProcessData">
        /// A dictionary of additional process data to be added to the import state
        /// </param>
        public static void AddImportState(Guid SessionId, string FileName, ImportStateItem.ImportMethod Method, long? PlatformOverride = null, Dictionary<string, object>? AdditionalProcessData = null)
        {
            _AddImportState(SessionId, FileName, Method, string.Empty, PlatformOverride, AdditionalProcessData);
        }

        /// <summary>
        /// Add an import state to the list
        /// </summary>
        /// <param name="SessionId">
        /// The session ID of the import
        /// </param>
        /// <param name="FileName">
        /// The name of the file being imported
        /// </param>
        /// <param name="Method">
        /// The method of import (ImportDirectory or WebUpload)
        /// </param>
        /// <param name="UserId">
        /// The user ID of the person importing the file, if the import is from the web
        /// </param>
        /// <param name="PlatformOverride">
        /// The platform override for the import
        /// </param>
        /// <param name="AdditionalProcessData">
        /// A dictionary of additional process data to be added to the import state
        /// </param>
        public static void AddImportState(Guid SessionId, string FileName, ImportStateItem.ImportMethod Method, string UserId, long? PlatformOverride = null, Dictionary<string, object>? AdditionalProcessData = null)
        {
            _AddImportState(SessionId, FileName, Method, UserId, PlatformOverride, AdditionalProcessData);
        }

        private static void _AddImportState(Guid SessionId, string FileName, ImportStateItem.ImportMethod Method, string UserId = "", long? PlatformOverride = null, Dictionary<string, object>? AdditionalProcessData = null)
        {
            if (_importStates.TryGetValue(SessionId, out ImportStateItem? existingBySession) && existingBySession != null)
            {
                // existing session found - ensure it's the same owner
                if (existingBySession.UserId != UserId)
                {
                    throw new InvalidOperationException("Session owner mismatch for import state.");
                }

                existingBySession.FileName = FileName;
                existingBySession.Method = Method;
                existingBySession.UserId = UserId;
                existingBySession.PlatformOverride = PlatformOverride;
                existingBySession.LastUpdated = DateTime.UtcNow;
                existingBySession.AdditionalData = AdditionalProcessData;
            }
            else
            {
                ImportStateItem? existingByFile = _importStates.Values.FirstOrDefault(x => x != null && x.FileName == FileName);
                if (existingByFile != null)
                {
                    existingByFile.FileName = FileName;
                    existingByFile.Method = Method;
                    existingByFile.UserId = UserId;
                    existingByFile.PlatformOverride = PlatformOverride;
                    existingByFile.LastUpdated = DateTime.UtcNow;
                    existingByFile.AdditionalData = AdditionalProcessData;
                }
                else
                {
                    ImportStateItem importState = new ImportStateItem
                    {
                        FileName = FileName,
                        Method = Method,
                        UserId = UserId,
                        PlatformOverride = PlatformOverride,
                        SessionId = SessionId,
                        AdditionalData = AdditionalProcessData
                    };
                    _importStates[SessionId] = importState;
                }
            }

            Logging.LogKey(Logging.LogType.Information, Logging.LogMessage.importgame_file_added_to_import_queue, new string[] { FileName, Method.ToString(), UserId });

            // check if there is an ImportQueueProcessor running
            ProcessQueue.QueueProcessor.QueueItem? queueItem = ProcessQueue.QueueProcessor.QueueItems.Find(x => x.ItemType == ProcessQueue.QueueItemType.ImportQueueProcessor);
            if (queueItem != null)
            {
                queueItem.ForceExecute();
            }
        }

        /// <summary>
        /// Update the import state
        /// </summary>
        /// <param name="SessionId">
        /// The session ID of the import
        /// </param>
        /// <param name="State">
        /// The state of the import (Pending, Processing, Completed, Failed)
        /// </param>
        /// <param name="Type">
        /// The type of import (Unknown, Rom, BIOS)
        /// </param>
        /// <param name="ProcessData">
        /// A dictionary of process data to be added to the import state
        /// </param>
        public static void UpdateImportState(Guid SessionId, ImportStateItem.ImportState State, ImportStateItem.ImportType Type, Dictionary<string, object>? ProcessData = null)
        {
            if (_importStates.TryGetValue(SessionId, out ImportStateItem? importState) && importState != null)
            {
                importState.State = State;
                importState.Type = Type;
                importState.LastUpdated = DateTime.UtcNow;
                if (ProcessData != null)
                {
                    if (importState.ProcessData == null)
                    {
                        importState.ProcessData = new Dictionary<string, object>();
                    }

                    foreach (KeyValuePair<string, object> kvp in ProcessData)
                    {
                        importState.ProcessData[kvp.Key] = kvp.Value;
                    }
                }
            }
        }

        /// <summary>
        /// Get the import state for a session ID
        /// </summary>
        /// <param name="SessionId">
        /// The session ID of the import
        /// </param>
        /// <returns>
        /// The live import state item for the session ID, or null if not found.
        /// </returns>
        /// <remarks>
        /// This method returns a mutable in-store reference and is intended for writer/update paths.
        /// Use <see cref="GetImportStateSnapshot(Guid)"/> for read-only/UI scenarios.
        /// </remarks>
        public static ImportStateItem? GetImportState(Guid SessionId)
        {
            if (_importStates.TryGetValue(SessionId, out ImportStateItem? importState) && importState != null)
            {
                return importState;
            }

            return null;
        }

        /// <summary>
        /// Get a snapshot copy of the import state for a session ID.
        /// </summary>
        /// <param name="SessionId">
        /// The session ID of the import.
        /// </param>
        /// <returns>
        /// A cloned import state item for the session ID, or null if not found.
        /// </returns>
        /// <remarks>
        /// This method is safe for read-only and UI use because the returned object is detached
        /// from the in-memory store and can be read without synchronization.
        /// </remarks>
        public static ImportStateItem? GetImportStateSnapshot(Guid SessionId)
        {
            if (_importStates.TryGetValue(SessionId, out ImportStateItem? importState) && importState != null)
            {
                return importState.Clone();
            }

            return null;
        }

        /// <summary>
        /// Remove an import state from the list
        /// </summary>
        /// <param name="SessionId">
        /// The session ID of the import
        /// </param>
        public static void RemoveImportState(Guid SessionId)
        {
            _importStates.TryRemove(SessionId, out _);
        }

        /// <summary>
        /// Remove old import states from the list
        /// </summary>
        /// <remarks>
        /// This method removes import states that are older than 60 minutes and have a state of Completed or Failed.
        /// </remarks>
        public static void RemoveOldImportStates()
        {
            try
            {
                DateTime now = DateTime.UtcNow;
                TimeSpan timeSpan = new TimeSpan(0, 60, 0);
                DateTime cutoff = now.Subtract(timeSpan);

                // remove completed import states older than 60 minutes
                List<ImportStateItem> oldCompleted = _importStates.Values
                    .Where(x => x != null && x.State == ImportStateItem.ImportState.Completed && x.LastUpdated < cutoff)
                    .ToList();
                foreach (ImportStateItem importState in oldCompleted)
                {
                    _importStates.TryRemove(importState.SessionId, out _);
                }

                // count completed import states in datetime order and remove old completed import states if there are more than 10
                List<ImportStateItem> completedImportStates = _importStates.Values
                    .Where(x => x != null && x.State == ImportStateItem.ImportState.Completed)
                    .OrderByDescending(x => x.LastUpdated)
                    .ToList();
                if (completedImportStates.Count > 10)
                {
                    List<ImportStateItem> oldCompletedImportStates = completedImportStates.Skip(10).ToList();
                    foreach (ImportStateItem importState in oldCompletedImportStates)
                    {
                        _importStates.TryRemove(importState.SessionId, out _);
                    }
                }

                // remove pending import states that don't have a file on disk
                List<ImportStateItem> missingPending = _importStates.Values
                    .Where(x => x != null && x.State == ImportStateItem.ImportState.Pending && (string.IsNullOrEmpty(x.FileName) || !File.Exists(x.FileName)))
                    .ToList();
                foreach (ImportStateItem importState in missingPending)
                {
                    _importStates.TryRemove(importState.SessionId, out _);
                }
            }
            catch (Exception)
            {
                // this is fine - if we fail to remove old import states, it's not the end of the world, and we don't want to crash the application because of it
            }
        }

        /// <summary>
        /// Scan the import directory for games and process them
        /// </summary>
        /// <param name="ImportPath">
        /// The path to the directory to scan
        /// </param>
        /// <exception cref="DirectoryNotFoundException">
        /// Thrown when the import directory does not exist
        /// </exception>
        public void ProcessDirectory(string ImportPath)
        {
            if (Directory.Exists(ImportPath))
            {
                string[] importContents = Directory.GetFiles(ImportPath, "*.*", SearchOption.AllDirectories);

                Logging.LogKey(Logging.LogType.Information, Logging.LogMessage.importgames_found_files_to_process, new string[] { importContents.Length.ToString(), ImportPath });

                // import files first
                int importCount = 1;
                foreach (string importContent in importContents)
                {
                    AddImportState(Guid.NewGuid(), importContent, ImportStateItem.ImportMethod.ImportDirectory);

                    importCount += 1;
                }

                DeleteOrphanedDirectories(ImportPath);
            }
            else
            {
                Logging.LogKey(Logging.LogType.Critical, Logging.LogMessage.importgames_import_directory_does_not_exist, new string[] { ImportPath });
                throw new DirectoryNotFoundException("Invalid path: " + ImportPath);
            }
        }

        /// <summary>
        /// Import a single game file
        /// </summary>
        /// <param name="FilePath">
        /// The path to the game file to import
        /// </param>
        /// <param name="Hash">
        /// The hash of the game file
        /// </param>
        /// <param name="GameFileInfo">
        /// A dictionary to store the results of the import
        /// </param>
        /// <param name="OverridePlatform">
        /// The platform to use for the game file
        /// </param>
        /// <param name="CallingSubTask">
        /// The calling subtask item, if the import is being performed as part of a library scan
        /// </param>
        public static void ImportGameFile(string FilePath, HashObject Hash, ref Dictionary<string, object> GameFileInfo, Platform? OverridePlatform, ProcessQueue.Plugins.ImportQueueProcessor.SubTaskItem? CallingSubTask = null)
        {
            try
            {
                GameFileInfo.Add("type", "rom");

                // check to make sure we don't already have this file imported
                Database db = new Database(Database.databaseType.MySql, Config.DatabaseConfiguration.ConnectionString);
                string sql = "";
                Dictionary<string, object> dbDict = new Dictionary<string, object>();

                sql = "SELECT COUNT(Id) AS count FROM view_Games_Roms WHERE MD5=@md5 AND SHA1=@sha1;";
                dbDict.Add("md5", Hash.md5hash);
                dbDict.Add("sha1", Hash.sha1hash);
                dbDict.Add("crc", Hash.crc32hash);
                DataTable importDB = db.ExecuteCMD(sql, dbDict);
                if ((Int64)importDB.Rows[0]["count"] > 0)
                {
                    if (FilePath.StartsWith(Config.LibraryConfiguration.LibraryImportDirectory))
                    {
                        // import source was the import directory
                        Logging.LogKey(Logging.LogType.Warning, Logging.LogMessage.importgame_file_already_in_database_moving_to_duplicates, new string[] { FilePath, Config.LibraryConfiguration.LibraryImportDuplicatesDirectory });

                        string targetPathWithFileName = FilePath.Replace(Config.LibraryConfiguration.LibraryImportDirectory, Config.LibraryConfiguration.LibraryImportDuplicatesDirectory);
                        string targetPath = Path.GetDirectoryName(targetPathWithFileName);

                        if (!Directory.Exists(targetPath))
                        {
                            Directory.CreateDirectory(targetPath);
                        }
                        File.Move(FilePath, targetPathWithFileName, true);
                    }
                    else if (FilePath.StartsWith(Config.LibraryConfiguration.LibraryUploadDirectory))
                    {
                        // import source was the upload directory
                        Logging.LogKey(Logging.LogType.Warning, Logging.LogMessage.importgame_file_already_in_database_skipping_import, new string[] { FilePath });

                        // delete the file
                        File.Delete(FilePath);
                    }

                    GameFileInfo.Add("status", "duplicate");
                }
                else
                {
                    Logging.LogKey(Logging.LogType.Information, Logging.LogMessage.importgame_file_not_in_database_processing, new string[] { FilePath });

                    GameLibrary.LibraryItem gameLibrary = GameLibrary.GetDefaultLibrary;
                    if (GameFileInfo.ContainsKey("libraryId"))
                    {
                        gameLibrary = GameLibrary.GetLibrary((int)GameFileInfo["libraryId"]).Result;
                    }

                    int totalSteps = 7;

                    if (CallingSubTask != null)
                    {
                        CallingSubTask.ParentSubTaskItem.CurrentState = "Computing file hashes";
                        CallingSubTask.ParentSubTaskItem.CurrentStateProgress = $"1 of {totalSteps}";

                    }
                    FileSignature fileSignature = new FileSignature();
                    FileHash fileHash = GetFileHashesAsync(gameLibrary, FilePath).Result;

                    if (CallingSubTask != null)
                    {
                        CallingSubTask.ParentSubTaskItem.CurrentState = "Determining file signature";
                        CallingSubTask.ParentSubTaskItem.CurrentStateProgress = $"2 of {totalSteps}";
                    }
                    var (updatedFileHash, discoveredSignature) = fileSignature.GetFileSignatureAsync(gameLibrary, fileHash).Result;

                    if (CallingSubTask != null)
                    {
                        CallingSubTask.ParentSubTaskItem.CurrentState = "Searching for metadata";
                        CallingSubTask.ParentSubTaskItem.CurrentStateProgress = $"3 of {totalSteps}";
                    }
                    if (discoveredSignature.Flags.GameId == 0)
                    {
                        try
                        {
                            HasheousClient.Models.Metadata.IGDB.Game? discoveredGame = SearchForGame(discoveredSignature, discoveredSignature.Flags.PlatformId, false).Result;
                            if (discoveredGame != null && discoveredGame.Id != null)
                            {
                                discoveredSignature.MetadataSources.AddGame((long)discoveredGame.Id, discoveredGame.Name, MetadataSources.IGDB);
                            }
                        }
                        catch (Exception ex)
                        {
                            Logging.LogKey(Logging.LogType.Warning, Logging.LogMessage.importgame_error_searching_for_game_in_igdb, new string[] { ex.Message });
                        }

                    }

                    bool sourceIsExternal = true;
                    if (GameFileInfo.ContainsKey("sourceIsExternal"))
                    {
                        sourceIsExternal = (bool)GameFileInfo["sourceIsExternal"];
                    }

                    // add to database
                    if (CallingSubTask != null)
                    {
                        CallingSubTask.ParentSubTaskItem.CurrentState = "Fetching metadata";
                        CallingSubTask.ParentSubTaskItem.CurrentStateProgress = $"4 of {totalSteps}";
                    }
                    Platform? determinedPlatform = Metadata.Platforms.GetPlatform((long)discoveredSignature.Flags.PlatformId).Result;
                    Game? determinedGame = Metadata.Games.GetGame(discoveredSignature.Flags.GameMetadataSource, discoveredSignature.Flags.GameId).Result;

                    if (CallingSubTask != null)
                    {
                        CallingSubTask.ParentSubTaskItem.CurrentState = "Fetching metadata assets";
                        CallingSubTask.ParentSubTaskItem.CurrentStateProgress = $"5 of {totalSteps}";
                    }
                    MetadataMap? map = MetadataManagement.NewMetadataMap((long)determinedPlatform.Id, discoveredSignature.Game.Name);

                    if (CallingSubTask != null)
                    {
                        CallingSubTask.ParentSubTaskItem.CurrentState = "Storing game in library";
                        CallingSubTask.ParentSubTaskItem.CurrentStateProgress = $"6 of {totalSteps}";
                    }
                    long RomId = StoreGame(gameLibrary, updatedFileHash, discoveredSignature, determinedPlatform, FilePath, 0, sourceIsExternal).Result;
                    gaseous_server.Classes.Roms.GameRomItem romItem = Roms.GetRom(RomId).Result;

                    // build return value
                    GameFileInfo.Add("romid", RomId);
                    GameFileInfo.Add("metadatamapid", map.Id);
                    GameFileInfo.Add("platform", determinedPlatform);
                    GameFileInfo.Add("game", determinedGame);
                    GameFileInfo.Add("signature", discoveredSignature);
                    GameFileInfo.Add("rom", romItem);
                    GameFileInfo.Add("status", "imported");

                    if (CallingSubTask != null)
                    {
                        CallingSubTask.ParentSubTaskItem.CurrentState = "Completed";
                        CallingSubTask.ParentSubTaskItem.CurrentStateProgress = $"7 of {totalSteps}";
                    }
                }
            }
            catch (Exception ex)
            {
                // handle the exception (e.g., log it)
                Logging.LogKey(Logging.LogType.Warning, Logging.LogMessage.importgame_failed, new[] { ex.Message }, ex);
            }
        }

        /// <summary>
        /// Store a game in the database and move the file to the library (if required)
        /// </summary>
        /// <param name="library">
        /// The library to store the game in
        /// </param>
        /// <param name="hash">
        /// The hash of the game file
        /// </param>
        /// <param name="signature">
        /// The signature of the game file
        /// </param>
        /// <param name="filePath">
        /// The path to the game file
        /// </param>
        /// <param name="romId">
        /// The ID of the ROM in the database (if it already exists, 0 if it doesn't)
        /// </param>
        /// <param name="SourceIsExternal">
        /// Whether the source of the file is external to the library
        /// </param>
        public static async Task<long> StoreGame(GameLibrary.LibraryItem library, FileHash hash, Signatures_Games signature, Platform platform, string filePath, long romId = 0, bool SourceIsExternal = false)
        {
            Database db = new Database(Database.databaseType.MySql, Config.DatabaseConfiguration.ConnectionString);

            string sql = "";

            Dictionary<string, object> dbDict = new Dictionary<string, object>();

            // add/get the metadata map
            MetadataMap? map = MetadataManagement.NewMetadataMap((long)platform.Id, signature.Game.Name);

            // add any metadata attributes that may be supplied as part of the signature
            if (signature.Game.UserManual != null)
            {
                if (signature.Game.UserManual.Length > 0)
                {
                    MetadataManagement.SetMetadataSupportData((long)map.Id, MetadataManagement.MetadataMapSupportDataTypes.UserManualLink, signature.Game.UserManual);
                }
            }

            // populate map with the sources from the signature if they don't already exist
            foreach (MetadataSources source in Enum.GetValues(typeof(MetadataSources)))
            {
                bool sourceExists = false;

                if (source != MetadataSources.None)
                {
                    // get the signature that matches this source
                    Signatures_Games.SourceValues.SourceValueItem? signatureSource = signature.MetadataSources.Games.Find(x => x.Source == source);

                    // get the metadata map for this source
                    map = MetadataManagement.NewMetadataMap((long)platform.Id, signature.Game.Name);
                    MetadataMap.MetadataMapItem? mapSource = map.MetadataMapItems.Find(x => x.SourceType == source);
                    if (signatureSource == null && mapSource != null)
                    {
                        // source exists in the map but not in the signature - remove it from the map if it's not marked as manual, otherwise set the automatic source id to null
                        if (mapSource.IsManual == false)
                        {
                            sql = "UPDATE MetadataMapBridge SET MetadataSourceId=-1, AutomaticMetadataSourceId=null, Preferred=0 WHERE ParentMapId=@id AND MetadataSourceType=@source;";
                        }
                        else
                        {
                            // source is marked as manual - only update the automatic source id
                            sql = "UPDATE MetadataMapBridge SET AutomaticMetadataSourceId=null WHERE ParentMapId=@id AND MetadataSourceType=@source;";
                        }
                        dbDict.Clear();
                        dbDict.Add("id", map.Id);
                        dbDict.Add("source", source);
                        await db.ExecuteCMDAsync(sql, dbDict);

                        if (mapSource.Preferred == true)
                        {
                            // this was a preferred source - update the preferred source to none
                            sql = "UPDATE MetadataMapBridge SET Preferred=1 WHERE ParentMapId=@id AND MetadataSourceType=@source;";
                            dbDict.Clear();
                            dbDict.Add("id", map.Id);
                            dbDict.Add("source", MetadataSources.None);
                            await db.ExecuteCMDAsync(sql, dbDict);
                        }
                        MetadataManagement.PurgeItemFromCache((long)map.Id);

                        Logging.LogKey(Logging.LogType.Information, Logging.LogMessage.importgame_no_source_found_for, new string[] { source.ToString() });
                        continue;
                    }
                    else if (signatureSource != null && mapSource == null)
                    {
                        // add the source to the map
                        bool preferred = false;
                        if (source == Config.MetadataConfiguration.DefaultMetadataSource)
                        {
                            preferred = true;
                        }
                        MetadataManagement.AddMetadataMapItem((long)map.Id, source, signatureSource.Id, preferred, false, signatureSource.Id);
                    }
                    else if (signatureSource == null && mapSource == null)
                    {
                        // source does not exist in the map or the signature - do nothing
                        Logging.LogKey(Logging.LogType.Information, Logging.LogMessage.importgame_no_source_found_for, new string[] { source.ToString() });
                        continue;
                    }
                    else
                    {
                        // update the source in the map - do not modify the preferred status, and only update if the source is not marked as manual
                        if (mapSource.IsManual == false)
                        {
                            // only update if the source is not marked as manual
                            MetadataManagement.UpdateMetadataMapItem((long)map.Id, source, signatureSource.Id, null, null, signatureSource.Id);
                        }
                        else
                        {
                            // source is marked as manual - only update the automatic source id
                            MetadataManagement.UpdateMetadataMapItem((long)map.Id, source, null, null, null, signatureSource.Id);
                        }
                    }
                }
            }

            // reload the map
            map = await MetadataManagement.GetMetadataMap((long)map.Id);

            // add or update the rom
            dbDict = new Dictionary<string, object>();
            long previousMetadataMapId = 0;
            if (romId == 0)
            {
                sql = "INSERT INTO Games_Roms (PlatformId, GameId, Name, OriginalFileName, Size, CRC, MD5, SHA1, SHA256, DevelopmentStatus, Attributes, RomType, RomTypeMedia, MediaLabel, RelativePath, MetadataSource, MetadataGameName, MetadataVersion, LibraryId, RomDataVersion, MetadataMapId) VALUES (@platformid, @gameid, @name, @originalfilename, @size, @crc, @md5, @sha1, @sha256, @developmentstatus, @Attributes, @romtype, @romtypemedia, @medialabel, @path, @metadatasource, @metadatagamename, @metadataversion, @libraryid, @romdataversion, @metadatamapid); SELECT CAST(LAST_INSERT_ID() AS SIGNED);";
            }
            else
            {
                DataTable existingRom = await db.ExecuteCMDAsync("SELECT MetadataMapId FROM Games_Roms WHERE Id=@id", new Dictionary<string, object>()
                {
                    { "id", romId }
                });
                if (existingRom.Rows.Count > 0 && existingRom.Rows[0]["MetadataMapId"] != DBNull.Value)
                {
                    previousMetadataMapId = (long)existingRom.Rows[0]["MetadataMapId"];
                }

                sql = "UPDATE Games_Roms SET PlatformId=@platformid, GameId=@gameid, Name=@name, Size=@size, CRC=@crc, MD5=@md5, SHA1=@sha1, SHA256=@sha256, DevelopmentStatus=@developmentstatus, Attributes=@Attributes, RomType=@romtype, RomTypeMedia=@romtypemedia, MediaLabel=@medialabel, MetadataSource=@metadatasource, MetadataGameName=@metadatagamename, MetadataVersion=@metadataversion, RomDataVersion=@romdataversion, MetadataMapId=@metadatamapid, DateUpdated=@dateupdated WHERE Id=@id;";
                dbDict.Add("id", romId);
            }

            string fileName = Path.GetFileName(filePath);
            string fileExt = Path.GetExtension(filePath);
            // if (SourcesThatAllowROMRename.Contains(signature.Rom.SignatureSource))
            // {
            //     // the source of the signature allows us to rename the ROM to match the game name - use the game name as the file name if it's not null or empty, otherwise use the original file name
            //     fileName = Common.ReturnValueIfNull(signature.Rom.Name, fileName).ToString();

            //     // santise the file name to remove any invalid characters
            //     fileName = fileName.Replace(":", " -").Replace("/", "-").Replace("\\", "-").Replace("*", "").Replace("?", "").Replace("\"", "").Replace("<", "").Replace(">", "").Replace("|", "");

            //     // ensure the file name ends with the same extension as the original file
            //     fileName = Path.ChangeExtension(fileName, fileExt);
            // }

            dbDict.Add("platformid", Common.ReturnValueIfNull(platform.Id, 0));
            dbDict.Add("gameid", 0); // set to 0 - no longer required as game is mapped using the MetadataMapBridge table
            dbDict.Add("name", fileName);
            dbDict.Add("originalfilename", Path.GetFileName(filePath));
            dbDict.Add("size", Common.ReturnValueIfNull(signature.Rom.Size, 0));
            dbDict.Add("md5", hash.Hash.md5hash);
            dbDict.Add("sha1", hash.Hash.sha1hash);
            dbDict.Add("sha256", hash.Hash.sha256hash);
            dbDict.Add("crc", hash.Hash.crc32hash);
            dbDict.Add("developmentstatus", Common.ReturnValueIfNull(signature.Rom.DevelopmentStatus, ""));
            dbDict.Add("metadatasource", signature.Rom.SignatureSource);
            dbDict.Add("metadatagamename", Common.StripVersionsFromFileName(signature.Game.Name));
            dbDict.Add("metadataversion", 2);
            dbDict.Add("libraryid", library.Id);
            dbDict.Add("romdataversion", 2);
            dbDict.Add("metadatamapid", map.Id);
            dbDict.Add("dateupdated", DateTime.UtcNow);

            if (signature.Rom.Attributes != null)
            {
                if (signature.Rom.Attributes.Count > 0)
                {
                    dbDict.Add("attributes", Newtonsoft.Json.JsonConvert.SerializeObject(signature.Rom.Attributes));
                }
                else
                {
                    dbDict.Add("attributes", "[ ]");
                }
            }
            else
            {
                dbDict.Add("attributes", "[ ]");
            }
            dbDict.Add("romtype", (int)signature.Rom.RomType);
            dbDict.Add("romtypemedia", Common.ReturnValueIfNull(signature.Rom.RomTypeMedia, ""));
            dbDict.Add("medialabel", Common.ReturnValueIfNull(signature.Rom.MediaLabel, ""));
            if (!SourceIsExternal)
            {
                dbDict.Add("path", Path.GetRelativePath(library.Path, filePath));
            }
            else
            {
                dbDict.Add("path", filePath);
            }

            DataTable romInsert = await db.ExecuteCMDAsync(sql, dbDict);
            if (romId == 0)
            {
                romId = (long)romInsert.Rows[0][0];
            }

            MetadataManagement.UpdateRomCount((long)map.Id);
            if (previousMetadataMapId != 0 && previousMetadataMapId != (long)map.Id)
            {
                MetadataManagement.UpdateRomCount(previousMetadataMapId);
            }

            // move to destination
            if (library.IsDefaultLibrary == true)
            {
                await MoveGameFile(romId, SourceIsExternal);
            }

            return romId;
        }

        public static async Task<Game> SearchForGame(gaseous_server.Models.Signatures_Games Signature, long PlatformId, bool FullDownload)
        {
            if (Signature.Flags != null)
            {
                if (Signature.Flags.GameId != null && Signature.Flags.GameId != 0)
                {
                    // game was determined elsewhere - probably a Hasheous server
                    try
                    {
                        return await Games.GetGame(MetadataSources.IGDB, Signature.Flags.GameId);
                    }
                    catch (Exception ex)
                    {
                        Logging.LogKey(Logging.LogType.Warning, Logging.LogMessage.importgame_failed_game_id_lookup, null, ex);
                    }
                }
            }

            // search discovered game - case insensitive exact match first
            Game determinedGame = new Game();

            string GameName = Signature.Game.Name;

            List<string> SearchCandidates = GetSearchCandidates(GameName);

            List<SearchType> searchTypesToUse = Config.MetadataSearchTypesToUse;

            foreach (SearchType searchType in searchTypesToUse)
            {
                Logging.LogKey(Logging.LogType.Information, Logging.LogMessage.importgame_search_type, new string[] { searchType.ToString() });
                Game[] games = await Metadata.Games.SearchForGame(SearchCandidates, PlatformId, searchType);
                if (games != null)
                {
                    if (games.Length == 1)
                    {
                        // exact match!
                        determinedGame = await Metadata.Games.GetGame(MetadataSources.IGDB, (long)games[0].Id);
                        Logging.LogKey(Logging.LogType.Information, Logging.LogMessage.importgame_igdb_game, new string[] { determinedGame.Name });
                        break;
                    }
                    else if (games.Length > 0)
                    {
                        Logging.LogKey(Logging.LogType.Information, Logging.LogMessage.importgame_search_results_found, new string[] { games.Length.ToString() });

                        // quite likely we've found sequels and alternate types
                        foreach (Game game in games)
                        {
                            foreach (string SearchCandidate in SearchCandidates)
                            {
                                if (game.Name == SearchCandidate)
                                {
                                    // found game title matches the search candidate
                                    determinedGame = await Metadata.Games.GetGame(MetadataSources.IGDB, (long)games[0].Id);
                                    Logging.LogKey(Logging.LogType.Information, Logging.LogMessage.importgame_found_exact_match);
                                    break;
                                }
                            }

                            if (determinedGame != null && determinedGame.Id != null)
                            {
                                break;
                            }
                        }
                    }
                    else
                    {
                        Logging.LogKey(Logging.LogType.Information, Logging.LogMessage.importgame_no_search_results_found);
                    }
                }
                else
                {
                    Logging.LogKey(Logging.LogType.Information, Logging.LogMessage.importgame_no_search_results_found);
                }
            }

            if (determinedGame == null)
            {
                determinedGame = new Game();
            }

            string destSlug = "";
            if (determinedGame.Id == null)
            {
                Logging.LogKey(Logging.LogType.Information, Logging.LogMessage.importgame_unable_to_determine_game);
            }

            return determinedGame;
        }

        public static async Task<List<Game>> SearchForGame_GetAll(string GameName, long PlatformId)
        {
            List<Game> searchResults = new List<Game>();

            List<string> SearchCandidates = GetSearchCandidates(GameName);

            foreach (SearchType searchType in Enum.GetValues(typeof(SearchType)))
            {
                if ((PlatformId == 0 && searchType == SearchType.searchNoPlatform) || (PlatformId != 0 && searchType != SearchType.searchNoPlatform))
                {
                    Game[] games = await Metadata.Games.SearchForGame(SearchCandidates, PlatformId, searchType);
                    foreach (Game foundGame in games)
                    {
                        bool gameInResults = false;
                        foreach (Game searchResult in searchResults)
                        {
                            if (searchResult.Id == foundGame.Id)
                            {
                                gameInResults = true;
                            }
                        }

                        if (gameInResults == false)
                        {
                            searchResults.Add(foundGame);
                        }
                    }
                }
            }

            return searchResults;
        }

        public static List<string> GetSearchCandidates(string GameName)
        {
            if (string.IsNullOrWhiteSpace(GameName))
            {
                return new List<string>();
            }

            List<string> searchCandidates = new List<string>();

            string NormalizeWhitespace(string value)
            {
                return Regex.Replace(value, @"\s+", " ").Trim();
            }

            string NormalizeDashes(string value)
            {
                return Regex.Replace(value, @"[\u2012\u2013\u2014\u2015\u2212]", "-");
            }

            void AddCandidate(string value)
            {
                string normalized = NormalizeWhitespace(value);
                if (!string.IsNullOrWhiteSpace(normalized))
                {
                    searchCandidates.Add(normalized);
                }
            }

            string baseName = NormalizeWhitespace(GameName);
            AddCandidate(baseName);

            string dashNormalized = NormalizeDashes(baseName);
            if (!string.Equals(dashNormalized, baseName, StringComparison.Ordinal))
            {
                AddCandidate(dashNormalized);
            }

            // remove common trailing version/revision markers while keeping the original
            string versionStripped = Regex.Replace(dashNormalized, @"\s*(?:v|ver\.?|version)\s*(\d+(?:\.\d+)*)\s*$", "", RegexOptions.IgnoreCase, TimeSpan.FromSeconds(1));
            if (!string.Equals(versionStripped, dashNormalized, StringComparison.Ordinal))
            {
                AddCandidate(versionStripped);
            }

            string revisionStripped = Regex.Replace(dashNormalized, @"\s*(?:rev(?:ision)?\.?)(?:\s*[A-Za-z0-9]+)?\s*$", "", RegexOptions.IgnoreCase, TimeSpan.FromSeconds(1));
            if (!string.Equals(revisionStripped, dashNormalized, StringComparison.Ordinal))
            {
                AddCandidate(revisionStripped);
            }

            // remove trailing bracketed metadata while keeping the original
            string bracketStripped = Regex.Replace(dashNormalized, @"\s*[\(\[][^\)\]]+[\)\]]\s*$", "", RegexOptions.IgnoreCase, TimeSpan.FromSeconds(1));
            if (!string.Equals(bracketStripped, dashNormalized, StringComparison.Ordinal))
            {
                AddCandidate(bracketStripped);
            }

            void AddDelimiterVariants(string value)
            {
                if (value.Contains(" - ", StringComparison.Ordinal))
                {
                    AddCandidate(value.Replace(" - ", ": "));
                    AddCandidate(value.Replace(" - ", " "));
                }

                if (value.Contains(": ", StringComparison.Ordinal))
                {
                    AddCandidate(value.Replace(": ", " "));
                }
            }

            void AddArticleVariants(string value)
            {
                if (value.StartsWith("The ", StringComparison.OrdinalIgnoreCase))
                {
                    string without = value.Substring(4).Trim();
                    AddCandidate(without);
                    AddCandidate($"{without}, The");
                }

                if (value.StartsWith("A ", StringComparison.OrdinalIgnoreCase))
                {
                    string without = value.Substring(2).Trim();
                    AddCandidate(without);
                    AddCandidate($"{without}, A");
                }

                if (value.StartsWith("An ", StringComparison.OrdinalIgnoreCase))
                {
                    string without = value.Substring(3).Trim();
                    AddCandidate(without);
                    AddCandidate($"{without}, An");
                }

                if (value.EndsWith(", The", StringComparison.OrdinalIgnoreCase))
                {
                    string without = value.Substring(0, value.Length - 5).Trim();
                    AddCandidate(without);
                    AddCandidate($"The {without}");
                }

                if (value.EndsWith(", A", StringComparison.OrdinalIgnoreCase))
                {
                    string without = value.Substring(0, value.Length - 3).Trim();
                    AddCandidate(without);
                    AddCandidate($"A {without}");
                }

                if (value.EndsWith(", An", StringComparison.OrdinalIgnoreCase))
                {
                    string without = value.Substring(0, value.Length - 4).Trim();
                    AddCandidate(without);
                    AddCandidate($"An {without}");
                }
            }

            // expand with delimiter and article variants
            foreach (string candidate in searchCandidates.ToList())
            {
                AddDelimiterVariants(candidate);
                AddArticleVariants(candidate);
            }

            // convert roman numerals to numbers (token-based)
            foreach (string candidate in searchCandidates.ToList())
            {
                string romanConverted = Regex.Replace(candidate, @"\b[IVXLCDM]+\b", match =>
                {
                    return Common.RomanNumerals.RomanToInt(match.Value).ToString();
                }, RegexOptions.IgnoreCase);

                if (!string.Equals(romanConverted, candidate, StringComparison.Ordinal))
                {
                    AddCandidate(romanConverted);
                }
            }

            // convert numbers to roman numerals (token-based)
            foreach (string candidate in searchCandidates.ToList())
            {
                string numberToRoman = Regex.Replace(candidate, @"\b(\d+)\b", match =>
                {
                    if (int.TryParse(match.Groups[1].Value, out int num) && num >= 1 && num <= 3999)
                    {
                        return Common.RomanNumerals.IntToRoman(num);
                    }
                    return match.Value;
                });

                if (!string.Equals(numberToRoman, candidate, StringComparison.Ordinal))
                {
                    AddCandidate(numberToRoman);
                }
            }

            // convert numbers to English words and vice versa (token-based)
            foreach (string candidate in searchCandidates.ToList())
            {
                // Convert numbers to words
                string numberToWords = Regex.Replace(candidate, @"\b(\d+)\b", match =>
                {
                    if (int.TryParse(match.Groups[1].Value, out int num) && num >= 0 && num <= 999999999)
                    {
                        return Common.Numbers.NumberToWords(num);
                    }
                    return match.Value;
                });

                if (!string.Equals(numberToWords, candidate, StringComparison.Ordinal))
                {
                    AddCandidate(numberToWords);
                }

                // Convert English number words to numbers (look for sequences of number words)
                string wordsToNumber = Regex.Replace(candidate, @"\b(?:Zero|One|Two|Three|Four|Five|Six|Seven|Eight|Nine|Ten|Eleven|Twelve|Thirteen|Fourteen|Fifteen|Sixteen|Seventeen|Eighteen|Nineteen|Twenty|Thirty|Forty|Fifty|Sixty|Seventy|Eighty|Ninety|Hundred|Thousand|Million|Billion)(?:\s+(?:Zero|One|Two|Three|Four|Five|Six|Seven|Eight|Nine|Ten|Eleven|Twelve|Thirteen|Fourteen|Fifteen|Sixteen|Seventeen|Eighteen|Nineteen|Twenty|Thirty|Forty|Fifty|Sixty|Seventy|Eighty|Ninety|Hundred|Thousand|Million|Billion))*\b", match =>
                {
                    var result = Common.Numbers.WordsToNumbers(match.Value);
                    return result.HasValue ? result.Value.ToString() : match.Value;
                }, RegexOptions.IgnoreCase);

                if (!string.Equals(wordsToNumber, candidate, StringComparison.Ordinal))
                {
                    AddCandidate(wordsToNumber);
                }
            }

            // remove duplicates while preserving order
            List<string> distinctCandidates = new List<string>();
            HashSet<string> seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (string candidate in searchCandidates)
            {
                string normalized = NormalizeWhitespace(candidate);
                if (string.IsNullOrWhiteSpace(normalized))
                {
                    continue;
                }

                if (seen.Add(normalized))
                {
                    distinctCandidates.Add(normalized);
                }
            }

            Logging.LogKey(Logging.LogType.Information, Logging.LogMessage.importgame_search_candidates, new string[] { String.Join(", ", distinctCandidates) });

            return distinctCandidates;
        }

        public static async Task<string> ComputeROMPath(long RomId)
        {
            Classes.Roms.GameRomItem rom = await Classes.Roms.GetRom(RomId);
            if (rom == null)
            {
                throw new Exception("Invalid RomId");
            }

            // get metadata
            MetadataMap? metadataMap = await Classes.MetadataManagement.GetMetadataMap(rom.MetadataMapId);
            if (metadataMap == null)
            {
                throw new Exception("No metadata map associated with rom");
            }
            MetadataMap.MetadataMapItem? metadataMapItem = metadataMap.PreferredMetadataMapItem;
            if (metadataMapItem == null)
            {
                throw new Exception("No preferred metadata map item associated with rom");
            }

            Platform? platform = await gaseous_server.Classes.Metadata.Platforms.GetPlatform(rom.PlatformId);
            if (platform == null)
            {
                throw new Exception("No platform associated with rom");
            }

            Game? game = await Classes.Metadata.Games.GetGame(metadataMapItem.SourceType, metadataMapItem.SourceId);
            if (game == null)
            {
                throw new Exception("No game associated with rom");
            }

            // build path
            string platformSlug = "Unknown Platform";
            if (platform != null)
            {
                platformSlug = platform.Slug;
            }
            string gameSlug = "Unknown Title";
            if (game != null)
            {
                if (game.Slug != null)
                {
                    gameSlug = game.Slug;
                }
                else
                {
                    gameSlug = game.Name;
                }
            }
            string safeRomName = Path.GetFileName(rom.Name);
            if (string.IsNullOrWhiteSpace(safeRomName))
            {
                safeRomName = "Unknown.rom";
            }

            string destination = GetContainedRomPath(GameLibrary.GetDefaultLibrary.Path, platformSlug, gameSlug, safeRomName);
            Directory.CreateDirectory(Path.GetDirectoryName(destination)!);
            return destination;
        }

        public static string GetContainedRomPath(string libraryPath, string platform, string game, string filename)
        {
            foreach (string component in new[] { platform, game, filename })
            {
                if (string.IsNullOrWhiteSpace(component) || component is "." or ".." ||
                    Path.IsPathRooted(component) || component.IndexOfAny(new[] { '/', '\\' }) >= 0)
                {
                    throw new InvalidOperationException("ROM destination contains an invalid path component.");
                }
            }

            string root = Path.GetFullPath(libraryPath);
            string destination = Path.GetFullPath(Path.Combine(root, platform, game, filename));
            string prefix = Path.EndsInDirectorySeparator(root) ? root : root + Path.DirectorySeparatorChar;
            StringComparison comparison = OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;
            if (!destination.StartsWith(prefix, comparison))
            {
                throw new InvalidOperationException("ROM destination is outside the library root.");
            }

            string current = root;
            foreach (string component in new[] { platform, game })
            {
                current = Path.Combine(current, component);
                if (Directory.Exists(current) && File.GetAttributes(current).HasFlag(FileAttributes.ReparsePoint))
                {
                    throw new InvalidOperationException("ROM destination contains a symbolic link.");
                }
            }

            return destination;
        }

        public static async Task<bool> MoveGameFile(long RomId, bool SourceIsExternal)
        {
            Classes.Roms.GameRomItem rom = Classes.Roms.GetRom(RomId).Result;
            string romPath = rom.Path;
            if (SourceIsExternal == true)
            {
                romPath = rom.RelativePath;
            }

            if (File.Exists(romPath))
            {
                string DestinationPath = romPath;
                try
                {
                    DestinationPath = await ComputeROMPath(RomId);
                }
                catch (Exception ex)
                {
                    Logging.LogKey(Logging.LogType.Information, Logging.LogMessage.movegamrom_unable_to_move_rom, null, ex);
                }

                if (romPath == DestinationPath)
                {
                    Logging.LogKey(Logging.LogType.Debug, Logging.LogMessage.movegamrom_destination_same_as_current_aborting);
                    return true;
                }
                else
                {
                    Logging.LogKey(Logging.LogType.Information, Logging.LogMessage.movegamrom_moving_file_to_destination, new string[] { romPath, DestinationPath });
                    if (File.Exists(DestinationPath))
                    {
                        Logging.LogKey(Logging.LogType.Information, Logging.LogMessage.movegamrom_same_name_exists_at_destination_aborting);
                        return false;
                    }
                    else
                    {
                        string? destinationDirectory = Path.GetDirectoryName(DestinationPath);
                        if (!string.IsNullOrWhiteSpace(destinationDirectory) && !Directory.Exists(destinationDirectory))
                        {
                            Directory.CreateDirectory(destinationDirectory);
                        }

                        File.Move(romPath, DestinationPath);

                        // update the db
                        Database db = new Database(Database.databaseType.MySql, Config.DatabaseConfiguration.ConnectionString);
                        string sql = "UPDATE Games_Roms SET RelativePath=@path WHERE Id=@id";
                        Dictionary<string, object> dbDict = new Dictionary<string, object>();
                        dbDict.Add("id", RomId);
                        dbDict.Add("path", Path.GetRelativePath(rom.Library.Path, DestinationPath));
                        await db.ExecuteCMDAsync(sql, dbDict);

                        return true;
                    }
                }
            }
            else
            {
                Logging.LogKey(Logging.LogType.Warning, Logging.LogMessage.movegamrom_file_appears_missing, new string[] { romPath });
                return false;
            }
        }

        public async Task OrganiseLibrary()
        {
            Logging.LogKey(Logging.LogType.Information, Logging.LogMessage.organiselibrary_starting_default_library_organisation);

            GameLibrary.LibraryItem library = GameLibrary.GetDefaultLibrary;

            // move rom files to their new location
            Database db = new Database(Database.databaseType.MySql, Config.DatabaseConfiguration.ConnectionString);
            string sql = "SELECT * FROM view_Games_Roms WHERE LibraryId = @libraryid";
            Dictionary<string, object> dbDict = new Dictionary<string, object>();
            dbDict.Add("libraryid", library.Id);
            DataTable romDT = await db.ExecuteCMDAsync(sql, dbDict);

            if (romDT.Rows.Count > 0)
            {
                for (int i = 0; i < romDT.Rows.Count; i++)
                {
                    SetStatus(i, romDT.Rows.Count, "Processing file " + romDT.Rows[i]["name"]);
                    Logging.LogKey(Logging.LogType.Information, Logging.LogMessage.organiselibrary_processing_rom, new string[] { i.ToString(), romDT.Rows.Count.ToString(), romDT.Rows[i]["name"].ToString() });
                    long RomId = (long)romDT.Rows[i]["id"];
                    await MoveGameFile(RomId, false);
                }
            }
            ClearStatus();

            // clean up empty directories
            DeleteOrphanedDirectories(GameLibrary.GetDefaultLibrary.Path);

            Logging.LogKey(Logging.LogType.Information, Logging.LogMessage.organiselibrary_finished_default_library_organisation);
        }

        public static void DeleteOrphanedDirectories(string startLocation)
        {
            foreach (var directory in Directory.GetDirectories(startLocation))
            {
                DeleteOrphanedDirectories(directory);

                string[] files = Directory.GetFiles(directory);
                string[] directories = Directory.GetDirectories(directory);

                if (files.Length == 0 &&
                    directories.Length == 0)
                {
                    Directory.Delete(directory, false);
                }
            }
        }

        public async Task LibrarySpecificScan(GameLibrary.LibraryItem library)
        {
            Logging.LogKey(Logging.LogType.Information, Logging.LogMessage.libraryscan_starting_scan_of_library, new string[] { library.Name });

            Database db = new Database(Database.databaseType.MySql, Config.DatabaseConfiguration.ConnectionString);

            // force load of platform mapping tables
            List<PlatformMapping.PlatformMapItem> _platformMap = PlatformMapping.PlatformMap;

            Logging.LogKey(Logging.LogType.Information, Logging.LogMessage.libraryscan_looking_for_duplicate_library_files_to_clean_up);
            DataTable duplicateMetadataMaps = await db.ExecuteCMDAsync("SELECT DISTINCT r1.MetadataMapId FROM Games_Roms r1 INNER JOIN Games_Roms r2 WHERE r1.Id > r2.Id AND r1.MD5 = r2.MD5 AND r1.LibraryId=@libraryid AND r2.LibraryId=@libraryid AND r1.MetadataMapId IS NOT NULL;", new Dictionary<string, object>()
            {
                { "libraryid", library.Id }
            });
            string duplicateSql = "DELETE r1 FROM Games_Roms r1 INNER JOIN Games_Roms r2 WHERE r1.Id > r2.Id AND r1.MD5 = r2.MD5 AND r1.LibraryId=@libraryid AND r2.LibraryId=@libraryid;";
            Dictionary<string, object> dupDict = new Dictionary<string, object>();
            dupDict.Add("libraryid", library.Id);
            await db.ExecuteCMDAsync(duplicateSql, dupDict);
            MetadataManagement.UpdateRomCounts(duplicateMetadataMaps.AsEnumerable().Where(row => row["MetadataMapId"] != DBNull.Value).Select(row => (long)row["MetadataMapId"]));

            string sql = "SELECT * FROM view_Games_Roms WHERE LibraryId=@libraryid ORDER BY `name`";
            Dictionary<string, object> dbDict = new Dictionary<string, object>();
            dbDict.Add("libraryid", library.Id);
            DataTable dtRoms = await db.ExecuteCMDAsync(sql, dbDict);

            // Remove database entries for files not in the correct library directory
            if (dtRoms.Rows.Count > 0)
            {
                var rowsToDelete = dtRoms.AsEnumerable()
                    .Where(row => !((string)row["Path"]).StartsWith(library.Path))
                    .Select(row => (Id: (long)row["Id"], Path: (string)row["Path"], MetadataMapId: (long)row["MetadataMapId"]))
                    .ToList();

                foreach (var entry in rowsToDelete)
                {
                    Logging.LogKey(Logging.LogType.Information, Logging.LogMessage.libraryscan_deleting_database_entry_for_file_with_incorrect_directory, new string[] { entry.Path });
                    string deleteSql = "DELETE FROM Games_Roms WHERE Id=@id AND LibraryId=@libraryid";
                    var deleteDict = new Dictionary<string, object>
                    {
                        { "id", entry.Id },
                        { "libraryid", library.Id }
                    };
                    await db.ExecuteCMDAsync(deleteSql, deleteDict);
                    MetadataManagement.UpdateRomCount(entry.MetadataMapId);
                }
            }

            sql = "SELECT * FROM view_Games_Roms WHERE LibraryId=@libraryid ORDER BY `name`";
            dtRoms = await db.ExecuteCMDAsync(sql, dbDict);

            // search for files in the library that aren't in the database
            Logging.LogKey(Logging.LogType.Information, Logging.LogMessage.libraryscan_looking_for_orphaned_library_files_to_add);
            string[] LibraryFiles = Directory.GetFiles(library.Path, "*.*", SearchOption.AllDirectories);
            int StatusCount = 0;
            foreach (string LibraryFile in LibraryFiles)
            {
                SetStatus(StatusCount, LibraryFiles.Length, "Processing file " + LibraryFile);
                if (
                    !Common.SkippableFiles.Contains<string>(Path.GetFileName(LibraryFile), StringComparer.OrdinalIgnoreCase) &&
                    PlatformMapping.SupportedFileExtensions.Contains(Path.GetExtension(LibraryFile), StringComparer.OrdinalIgnoreCase)
                    )
                {
                    // check if file is in database
                    bool romFound = dtRoms.AsEnumerable().Any(row =>
                        (string)row["Path"] == LibraryFile
                    );

                    if (romFound == false)
                    {
                        Guid sessionId = Guid.NewGuid();
                        AddImportState(sessionId, LibraryFile, ImportStateItem.ImportMethod.LibraryScan, AdditionalProcessData: new Dictionary<string, object>()
                        {
                            { "libraryId", library.Id }
                        });
                    }
                }
                StatusCount += 1;
            }
            ClearStatus();

            sql = "SELECT * FROM view_Games_Roms WHERE LibraryId=@libraryid ORDER BY `name`";
            dtRoms = await db.ExecuteCMDAsync(sql, dbDict);

            // Check all roms to see if their local file still exists
            Logging.LogKey(Logging.LogType.Information, Logging.LogMessage.libraryscan_checking_library_files_exist_on_disk);
            StatusCount = 0;

            if (dtRoms.Rows.Count > 0)
            {
                string[] supportedExtensions = PlatformMapping.SupportedFileExtensions.ToArray();
                HashSet<string> skippableFiles = new HashSet<string>(Common.SkippableFiles, StringComparer.OrdinalIgnoreCase);

                for (var i = 0; i < dtRoms.Rows.Count; i++, StatusCount++)
                {
                    long romId = (long)dtRoms.Rows[i]["Id"];
                    string romPath = (string)dtRoms.Rows[i]["Path"];

                    SetStatus(StatusCount, dtRoms.Rows.Count, $"Processing file {romPath}");
                    Logging.LogKey(Logging.LogType.Information, Logging.LogMessage.libraryscan_processing_rom_at_path, new string[] { romPath });

                    string fileName = Path.GetFileName(romPath);
                    string fileExt = Path.GetExtension(romPath);

                    bool fileExists = File.Exists(romPath);
                    bool isSkippable = skippableFiles.Contains(fileName);
                    bool isSupportedExt = supportedExtensions.Contains(fileExt, StringComparer.OrdinalIgnoreCase);

                    if (fileExists && !isSkippable && isSupportedExt)
                    {
                        string computedPath = romPath;
                        try
                        {
                            computedPath = await ComputeROMPath(romId);
                        }
                        catch (Exception ex)
                        {
                            Logging.LogKey(Logging.LogType.Warning, Logging.LogMessage.libraryscan_unable_to_compute_path, null, ex);
                        }

                        if (library.IsDefaultLibrary && romPath != computedPath)
                        {
                            Logging.LogKey(Logging.LogType.Information, Logging.LogMessage.libraryscan_rom_found_needs_to_be_moved, new string[] { romPath });
                            await MoveGameFile(romId, false);
                        }
                        else
                        {
                            Logging.LogKey(Logging.LogType.Information, Logging.LogMessage.libraryscan_rom_found, new string[] { romPath });
                        }
                    }
                    else
                    {
                        // File doesn't exist where it's supposed to be! Delete it from the db
                        Logging.LogKey(Logging.LogType.Warning, Logging.LogMessage.libraryscan_deleting_orphaned_database_entry_for_file, new string[] { romPath });

                        string deleteSql = "DELETE FROM Games_Roms WHERE Id = @id AND LibraryId = @libraryid";
                        var deleteDict = new Dictionary<string, object>
                        {
                            { "id", romId },
                            { "libraryid", library.Id }
                        };
                        await db.ExecuteCMDAsync(deleteSql, deleteDict);
                        MetadataManagement.UpdateRomCount((long)dtRoms.Rows[i]["MetadataMapId"]);
                    }
                }
            }

            Logging.LogKey(Logging.LogType.Information, Logging.LogMessage.libraryscan_library_scan_completed);
        }
    }
}
