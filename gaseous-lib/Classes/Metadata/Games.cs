using System;
using System.Data;
using System.Security.Cryptography.X509Certificates;
using System.Threading.Tasks;
using gaseous_server.Classes.Plugins.MetadataProviders;
using gaseous_server.Classes.Plugins.MetadataProviders.MetadataTypes;
using gaseous_server.Models;

namespace gaseous_server.Classes.Metadata
{
    public class Games
    {
        /// <summary>
        /// Sources are in order: ScreenScaper, TheGamesDB
        /// </summary>
        public static readonly List<FileSignature.MetadataSources> clearLogoSources = new List<FileSignature.MetadataSources>{
                FileSignature.MetadataSources.ScreenScraper,
                FileSignature.MetadataSources.TheGamesDb
            };

        public Games()
        {

        }

        public class InvalidGameId : Exception
        {
            public InvalidGameId(long Id) : base("Unable to find Game by id " + Id)
            { }
        }

        public static async Task<Game?> GetGame(FileSignature.MetadataSources SourceType, long? Id, bool Massage = true, bool ForceRefresh = false)
        {
            if ((Id == 0) || (Id == null))
            {
                return null;
            }
            else
            {
                Game? RetVal = await Metadata.GetMetadataAsync<Game>(SourceType, (long)Id, ForceRefresh);
                if (RetVal == null)
                {
                    return null;
                }

                RetVal.SourceType = SourceType;
                long? metadataMap = MetadataManagement.GetMetadataMapIdFromSourceId(SourceType, (long)Id);
                if (metadataMap == null)
                {
                    metadataMap = MetadataManagement.GetMetadataMapIdFromSourceId(SourceType, (long)Id, false);
                }

                if (metadataMap != null)
                {
                    RetVal.MetadataMapId = (long)metadataMap;
                }

                if (Massage == true)
                {
                    RetVal = await MassageResult(RetVal);
                }

                return RetVal;
            }
        }

        public static Game GetGame(DataRow dataRow)
        {
            return Storage.BuildCacheObject<Game>(new Game(), dataRow);
        }

        private static async Task<Game> MassageResult(Game result)
        {
            Game? parentGame = null;

            if (result.ParentGame != null)
            {
                parentGame = await GetGame(result.MetadataSource, (long)result.ParentGame, false);
            }

            // get cover art from parent if this has no cover
            if (result.Cover == null)
            {
                Logging.LogKey(Logging.LogType.Information, Logging.LogMessage.gamemetadata_cover_art_missing_fetching_from_parent);
                result.Cover = parentGame.Cover;
            }

            // get missing metadata from parent if this is a port
            if (result.GameType == 11) // 11 = Port
            {
                if (result.Summary == null)
                {
                    if (result.ParentGame != null)
                    {
                        Logging.LogKey(Logging.LogType.Information, Logging.LogMessage.gamemetadata_summary_missing_fetching_from_parent);
                        result.Summary = parentGame.Summary;
                    }
                }
            }

            // get associated metadataMapIds
            List<long> metadataMapIds = await MetadataManagement.GetAssociatedMetadataMapIds(result.MetadataMapId);
            List<MetadataMap> metadataMaps = new List<MetadataMap>();
            foreach (long metadataMapId in metadataMapIds)
            {
                MetadataMap? metadataMap = await MetadataManagement.GetMetadataMap(metadataMapId);
                if (metadataMap != null)
                {
                    metadataMaps.Add(metadataMap);
                }
            }

            result.AgeRatingsBySource = await AgeRatings.GetMapAgeRatingIdsAsync(result.MetadataMapId);

            // search for a clear logo
            result.ClearLogos = new Dictionary<FileSignature.MetadataSources, List<long>>();
            Database db = new Database(Database.databaseType.MySql, Config.DatabaseConfiguration.ConnectionString);
            foreach (FileSignature.MetadataSources source in clearLogoSources)
            {
                foreach (MetadataMap metadataMap in metadataMaps)
                {
                    // select the source from the metadataMapItems
                    if (metadataMap.MetadataMapItems == null)
                    {
                        continue;
                    }
                    if (metadataMap.MetadataMapItems.Count == 0)
                    {
                        continue;
                    }

                    MetadataMap.MetadataMapItem? metadataMapItem = metadataMap.MetadataMapItems.FirstOrDefault(x => x.SourceType == source);

                    if (metadataMapItem != null)
                    {
                        // force refresh of game data
                        await GetGame(source, metadataMapItem.SourceId, false);

                        // found a valid source - check if there is a clear logo
                        string sql = "SELECT * FROM Metadata_ClearLogo WHERE SourceId = @sourceid AND Game = @gameid;";
                        Dictionary<string, object> dbDict = new Dictionary<string, object>
                        {
                            { "sourceid", (int)source },
                            { "gameid", metadataMapItem.SourceId }
                        };
                        DataTable data = await db.ExecuteCMDAsync(sql, dbDict);
                        foreach (DataRow row in data.Rows)
                        {
                            if (result.ClearLogos.ContainsKey(source) == false)
                            {
                                result.ClearLogos.Add(source, new List<long>());
                            }
                            result.ClearLogos[source].Add((long)row["Id"]);
                        }

                        if (result.ClearLogos.Count > 0)
                        {
                            // found a valid source, break out of the loop
                            break;
                        }
                    }
                }
            }

            return result;
        }

        private static bool AllowNoPlatformSearch = false;

        public static async Task<Game[]> SearchForGame(List<string> SearchCandidates, long PlatformId, gaseous_server.Classes.Plugins.MetadataProviders.MetadataTypes.SearchType searchType)
        {
            // search local first
            Game[] games = [];
            Logging.LogKey(Logging.LogType.Information, Logging.LogMessage.gamesearch_attempting_local_search_for, new string[] { searchType.ToString(), String.Join(", ", SearchCandidates) });
            foreach (string SearchString in SearchCandidates)
            {
                games = await _SearchForGameDatabase(SearchString, PlatformId, searchType);
            }

            if (games.Length == 0)
            {
                // fall back to online search
                Logging.LogKey(Logging.LogType.Information, Logging.LogMessage.gamesearch_falling_back_to_remote_search_for, new string[] { searchType.ToString(), String.Join(", ", SearchCandidates) });
                games = await Metadata.SearchGamesAsync(searchType, PlatformId, SearchCandidates);
            }
            return games;
        }

        private static async Task<Game[]> _SearchForGameDatabase(string SearchString, long PlatformId, gaseous_server.Classes.Plugins.MetadataProviders.MetadataTypes.SearchType searchType)
        {
            string whereClause = "";
            Dictionary<string, object> dbDict = new Dictionary<string, object>();

            bool allowSearch = true;
            switch (searchType)
            {
                case gaseous_server.Classes.Plugins.MetadataProviders.MetadataTypes.SearchType.searchNoPlatform:
                    whereClause = "MATCH(`Name`) AGAINST (@gamename)";
                    dbDict.Add("platformid", PlatformId);
                    dbDict.Add("gamename", SearchString);

                    allowSearch = AllowNoPlatformSearch;
                    break;
                case gaseous_server.Classes.Plugins.MetadataProviders.MetadataTypes.SearchType.search:
                    whereClause = "PlatformsId = @platformid AND MATCH(`Name`) AGAINST (@gamename)";
                    dbDict.Add("platformid", PlatformId);
                    dbDict.Add("gamename", SearchString);
                    break;
                case gaseous_server.Classes.Plugins.MetadataProviders.MetadataTypes.SearchType.wherefuzzy:
                    whereClause = "PlatformsId = @platformid AND `Name` LIKE @gamename";
                    dbDict.Add("platformid", PlatformId);
                    dbDict.Add("gamename", "%" + SearchString + "%");
                    break;
                case gaseous_server.Classes.Plugins.MetadataProviders.MetadataTypes.SearchType.where:
                    whereClause = "PlatformsId = @platformid AND `Name` = @gamename";
                    dbDict.Add("platformid", PlatformId);
                    dbDict.Add("gamename", SearchString);
                    break;
            }

            string sql = "SELECT Game.Id, Game.`Name`, Game.Slug, Relation_Game_Platforms.PlatformsId AS PlatformsId, Game.Summary FROM gaseous.Metadata_Game AS `Game` JOIN Relation_Game_Platforms ON Game.Id = Relation_Game_Platforms.GameId AND Game.SourceId = Relation_Game_Platforms.GameSourceId WHERE " + whereClause + ";";


            // get Game metadata
            Game[]? results = new Game[0];
            if (allowSearch == true)
            {
                List<Game> searchResults = new List<Game>();
                Database db = new Database(Database.databaseType.MySql, Config.DatabaseConfiguration.ConnectionString);
                DataTable data = await db.ExecuteCMDAsync(sql, dbDict);
                foreach (DataRow row in data.Rows)
                {
                    Game game = new Game
                    {
                        Id = (long)row["Id"],
                        Name = (string)Common.ReturnValueIfNull(row["Name"], ""),
                        Slug = (string)Common.ReturnValueIfNull(row["Slug"], ""),
                        Summary = (string)Common.ReturnValueIfNull(row["Summary"], "")
                    };
                    searchResults.Add(game);
                }

                results = searchResults.ToArray();
            }

            return results;
        }

        public static async Task<List<AvailablePlatformItem>> GetAvailablePlatformsAsync(string UserId, FileSignature.MetadataSources SourceType, long GameId)
        {
            Database db = new Database(Database.databaseType.MySql, Config.DatabaseConfiguration.ConnectionString);
            string sql = @"
SELECT DISTINCT
	view_Games_Roms.MetadataMapId,
    view_Games_Roms.MetadataGameName,
    view_Games_Roms.GameId,
    view_Games_Roms.PlatformId,
    view_Games_Roms.UserManualLink,
    Platform.`Name`,
    User_RecentPlayedRoms.UserId AS MostRecentUserId,
    User_RecentPlayedRoms.RomId AS MostRecentRomId,
    CASE User_RecentPlayedRoms.IsMediaGroup
        WHEN 0 THEN GMR.`Name`
        WHEN 1 THEN view_Games_Roms.`MetadataGameName`
        ELSE NULL
    END AS `MostRecentRomName`,
    User_RecentPlayedRoms.IsMediaGroup AS MostRecentRomIsMediaGroup,
    User_GameFavouriteRoms.UserId AS FavouriteUserId,
    User_GameFavouriteRoms.RomId AS FavouriteRomId,
    CASE User_GameFavouriteRoms.IsMediaGroup
        WHEN 0 THEN GFV.`Name`
        WHEN 1 THEN view_Games_Roms.`MetadataGameName`
        ELSE NULL
    END AS `FavouriteRomName`,
    User_GameFavouriteRoms.IsMediaGroup AS FavouriteRomIsMediaGroup,
    (SELECT 
            MAX(SessionTime)
        FROM
            UserTimeTracking
        WHERE
            UserId = @userid
                AND PlatformId = view_Games_Roms.PlatformId
                AND GameId = view_Games_Roms.MetadataMapId) AS SessionTime
FROM
    view_Games_Roms
        LEFT JOIN
    `Metadata_Platform` AS `Platform` ON view_Games_Roms.PlatformId = Platform.Id AND Platform.SourceId = view_Games_Roms.GameIdType
        LEFT JOIN
    User_RecentPlayedRoms ON User_RecentPlayedRoms.UserId = @userid
        AND User_RecentPlayedRoms.GameId = view_Games_Roms.MetadataMapId
        AND User_RecentPlayedRoms.PlatformId = view_Games_Roms.PlatformId
        LEFT JOIN
    User_GameFavouriteRoms ON User_GameFavouriteRoms.UserId = @userid
        AND User_GameFavouriteRoms.GameId = view_Games_Roms.MetadataMapId
        AND User_GameFavouriteRoms.PlatformId = view_Games_Roms.PlatformId
        LEFT JOIN
    view_Games_Roms AS GMR ON GMR.Id = User_RecentPlayedRoms.RomId
        LEFT JOIN
    view_Games_Roms AS GFV ON GFV.Id = User_GameFavouriteRoms.RomId
WHERE
    view_Games_Roms.GameIdType = @sourcetype AND view_Games_Roms.GameId = @gameid
ORDER BY Platform.`Name`, view_Games_Roms.MetadataGameName;";
            Dictionary<string, object> dbDict = new Dictionary<string, object>
            {
                { "sourcetype", (int)SourceType },
                { "gameid", GameId },
                { "userid", UserId }
            };
            DataTable data = await db.ExecuteCMDAsync(sql, dbDict);

            PlatformMapping platformMapping = new PlatformMapping();
            List<AvailablePlatformItem> platforms = new List<AvailablePlatformItem>();
            foreach (DataRow row in data.Rows)
            {
                HasheousClient.Models.Metadata.IGDB.Platform platform = await Platforms.GetPlatform((long)row["PlatformId"], FileSignature.MetadataSources.None);

                // get the user emulator configuration
                PlatformMapping.UserEmulatorConfiguration? emulatorConfiguration = await platformMapping.GetUserEmulator(UserId, (long)row["MetadataMapId"], (long)platform.Id);

                // if no user configuration, get the platform emulator configuration
                if (emulatorConfiguration == null)
                {
                    if (platform.Id != 0)
                    {
                        Models.PlatformMapping.PlatformMapItem platformMap = await PlatformMapping.GetPlatformMap((long)platform.Id);
                        if (platformMap != null)
                        {
                            emulatorConfiguration = new PlatformMapping.UserEmulatorConfiguration
                            {
                                EmulatorType = platformMap.WebEmulator.Type,
                                Core = platformMap.WebEmulator.Core,
                                EnableBIOSFiles = platformMap.EnabledBIOSHashes,
                                AdditionalFiles = platformMap.WebEmulator.AdditionalFiles
                            };
                        }
                    }
                }

                // if still no emulator configuration, create a blank one
                if (emulatorConfiguration == null)
                {
                    emulatorConfiguration = new PlatformMapping.UserEmulatorConfiguration
                    {
                        EmulatorType = "",
                        Core = "",
                        EnableBIOSFiles = new List<string>(),
                        AdditionalFiles = new Dictionary<string, string>()
                    };
                }

                long? LastPlayedRomId = null;
                bool? LastPlayedIsMediagroup = false;
                string? LastPlayedRomName = null;
                if (row["MostRecentRomId"] != DBNull.Value)
                {
                    LastPlayedRomId = (long?)row["MostRecentRomId"];
                    LastPlayedIsMediagroup = (bool)row["MostRecentRomIsMediaGroup"];
                    if (row["MostRecentRomName"] != System.DBNull.Value)
                    {
                        LastPlayedRomName = string.IsNullOrEmpty((string?)row["MostRecentRomName"]) ? "" : (string)row["MostRecentRomName"];
                    }
                }

                long? FavouriteRomId = null;
                bool? FavouriteRomIsMediagroup = false;
                string? FavouriteRomName = null;
                if (row["FavouriteRomId"] != DBNull.Value)
                {
                    FavouriteRomId = (long?)row["FavouriteRomId"];
                    FavouriteRomIsMediagroup = (bool)row["FavouriteRomIsMediaGroup"];
                    if (row["FavouriteRomName"] != System.DBNull.Value)
                    {
                        FavouriteRomName = string.IsNullOrEmpty((string?)row["FavouriteRomName"]) ? "" : (string)row["FavouriteRomName"];
                    }
                }

                string? UserManualLink = null;
                if (row["UserManualLink"] != DBNull.Value)
                {
                    UserManualLink = string.IsNullOrEmpty((string?)row["UserManualLink"]) ? "" : (string)row["UserManualLink"];
                }

                DateTime? LastPlayed = null;
                if (row["SessionTime"] != DBNull.Value)
                {
                    LastPlayed = row["SessionTime"] as DateTime?;
                }

                AvailablePlatformItem valuePair = new AvailablePlatformItem
                {
                    Id = platform.Id,
                    Name = platform.Name,
                    MetadataMapId = (long)row["MetadataMapId"],
                    MetadataGameName = (string)row["MetadataGameName"],
                    emulatorConfiguration = emulatorConfiguration,
                    LastPlayedRomId = LastPlayedRomId,
                    LastPlayedRomIsMediagroup = LastPlayedIsMediagroup,
                    LastPlayedRomName = LastPlayedRomName,
                    FavouriteRomId = FavouriteRomId,
                    FavouriteRomIsMediagroup = FavouriteRomIsMediagroup,
                    FavouriteRomName = FavouriteRomName,
                    UserManualLink = UserManualLink,
                    LastPlayed = LastPlayed
                };
                platforms.Add(valuePair);
            }

            // sort platforms by the Name attribute
            platforms.Sort((x, y) => x.Name.CompareTo(y.Name));

            return platforms;
        }

        public static async Task GameSetFavouriteRom(string UserId, long GameId, long PlatformId, long RomId, bool IsMediaGroup)
        {
            Database db = new Database(Database.databaseType.MySql, Config.DatabaseConfiguration.ConnectionString);
            string sql = "DELETE FROM User_GameFavouriteRoms WHERE UserId = @userid AND GameId = @gameid AND PlatformId = @platformid; INSERT INTO User_GameFavouriteRoms (UserId, GameId, PlatformId, RomId, IsMediaGroup) VALUES (@userid, @gameid, @platformid, @romid, @ismediagroup);";
            Dictionary<string, object> dbDict = new Dictionary<string, object>
            {
                { "userid", UserId },
                { "gameid", GameId },
                { "platformid", PlatformId },
                { "romid", RomId },
                { "ismediagroup", IsMediaGroup }
            };
            await db.ExecuteCMDAsync(sql, dbDict);
        }

        public static async Task GameClearFavouriteRom(string UserId, long GameId, long PlatformId)
        {
            Database db = new Database(Database.databaseType.MySql, Config.DatabaseConfiguration.ConnectionString);
            string sql = "DELETE FROM User_GameFavouriteRoms WHERE UserId = @userid AND GameId = @gameid AND PlatformId = @platformid;";
            Dictionary<string, object> dbDict = new Dictionary<string, object>
            {
                { "userid", UserId },
                { "gameid", GameId },
                { "platformid", PlatformId }
            };
            await db.ExecuteCMDAsync(sql, dbDict);
        }

        public class AvailablePlatformItem : HasheousClient.Models.Metadata.IGDB.Platform
        {
            public long MetadataMapId { get; set; }
            public string? MetadataGameName { get; set; }
            public PlatformMapping.UserEmulatorConfiguration emulatorConfiguration { get; set; }
            public long? LastPlayedRomId { get; set; }
            public bool? LastPlayedRomIsMediagroup { get; set; }
            public string? LastPlayedRomName { get; set; }
            public long? FavouriteRomId { get; set; }
            public bool? FavouriteRomIsMediagroup { get; set; }
            public string? FavouriteRomName { get; set; }
            public string? UserManualLink { get; set; }
            public DateTime? LastPlayed { get; set; }
        }

        public class MinimalGameItem
        {
            public MinimalGameItem()
            {

            }

            public MinimalGameItem(Game gameObject)
            {
                this.PlatformIds = gameObject.Platforms;
                this.Id = gameObject.Id;
                this.MetadataMapId = gameObject.MetadataMapId;
                this.MetadataSource = gameObject.MetadataSource;
                this.Name = gameObject.Name;
                this.Slug = gameObject.Slug;
                this.Summary = gameObject.Summary;
                this.TotalRating = gameObject.TotalRating;
                this.TotalRatingCount = gameObject.TotalRatingCount;
                this.Cover = gameObject.Cover;
                this.Artworks = gameObject.Artworks;
                this.Screenshots = gameObject.Screenshots;
                this.FirstReleaseDate = gameObject.FirstReleaseDate;
                this.AgeGroup = gameObject.AgeGroupId;

                if (gameObject != null)
                {
                    // compile genres
                    this.Genres = new List<string>();
                    if (gameObject.Genres != null)
                    {
                        foreach (long genreId in gameObject.Genres)
                        {
                            if (gameObject.MetadataSource.Equals(FileSignature.MetadataSources.None))
                            {
                                continue;
                            }
                            HasheousClient.Models.Metadata.IGDB.Genre? genre = Classes.Metadata.Genres.GetGenres(gameObject.MetadataSource, genreId).Result;
                            if (genre != null)
                            {
                                if (!this.Genres.Contains(genre.Name))
                                {
                                    this.Genres.Add(genre.Name);
                                }
                            }
                        }
                    }

                    // compile themes
                    this.Themes = new List<string>();
                    if (gameObject.Themes != null)
                    {
                        foreach (long themeId in gameObject.Themes)
                        {
                            if (gameObject.MetadataSource.Equals(FileSignature.MetadataSources.None))
                            {
                                continue;
                            }
                            HasheousClient.Models.Metadata.IGDB.Theme? theme = Classes.Metadata.Themes.GetGame_ThemesAsync(gameObject.MetadataSource, themeId).Result;
                            if (theme != null)
                            {
                                if (!this.Themes.Contains(theme.Name))
                                {
                                    this.Themes.Add(theme.Name);
                                }
                            }
                        }
                    }

                    // compile players
                    this.Players = new List<string>();
                    if (gameObject.GameModes != null)
                    {
                        foreach (long playerId in gameObject.GameModes)
                        {
                            if (gameObject.MetadataSource.Equals(FileSignature.MetadataSources.None))
                            {
                                continue;
                            }
                            HasheousClient.Models.Metadata.IGDB.GameMode? player = Classes.Metadata.GameModes.GetGame_Modes(gameObject.MetadataSource, playerId).Result;
                            if (player != null)
                            {
                                if (!this.Players.Contains(player.Name))
                                {
                                    this.Players.Add(player.Name);
                                }
                            }
                        }
                    }

                    // compile perspectives
                    this.Perspectives = new List<string>();
                    if (gameObject.PlayerPerspectives != null)
                    {
                        foreach (long perspectiveId in gameObject.PlayerPerspectives)
                        {
                            if (gameObject.MetadataSource.Equals(FileSignature.MetadataSources.None))
                            {
                                continue;
                            }
                            PlayerPerspective? perspective = Classes.Metadata.PlayerPerspectives.GetGame_PlayerPerspectives(gameObject.MetadataSource, perspectiveId).Result;
                            if (perspective != null)
                            {
                                if (!this.Perspectives.Contains(perspective.Name))
                                {
                                    this.Perspectives.Add(perspective.Name);
                                }
                            }
                        }
                    }

                    // compile age ratings
                    this.AgeRatings = new List<AgeRating>();
                    var ratingsBySource = gameObject.AgeRatingsBySource;
                    if (ratingsBySource == null && gameObject.MetadataMapId > 0)
                    {
                        ratingsBySource = Classes.Metadata.AgeRatings.GetMapAgeRatingIdsAsync(gameObject.MetadataMapId).Result;
                    }
                    if ((ratingsBySource == null || ratingsBySource.Count == 0) && gameObject.AgeRatings != null)
                    {
                        ratingsBySource = new Dictionary<FileSignature.MetadataSources, List<long>> { { gameObject.MetadataSource, gameObject.AgeRatings } };
                    }

                    // one rating per board; earlier (preferred) sources win
                    HashSet<long> seenBoards = new HashSet<long>();
                    foreach (var sourceRatings in ratingsBySource ?? new Dictionary<FileSignature.MetadataSources, List<long>>())
                    {
                        if (sourceRatings.Key.Equals(FileSignature.MetadataSources.None))
                        {
                            continue;
                        }
                        foreach (long ageRatingId in sourceRatings.Value)
                        {
                            AgeRating? rating = Classes.Metadata.AgeRatings.GetAgeRating(sourceRatings.Key, ageRatingId).Result;
                            if (rating != null && seenBoards.Add(rating.Organization))
                            {
                                this.AgeRatings.Add(rating);
                            }
                        }
                    }
                }
            }

            public List<long>? PlatformIds { get; set; }
            public long? Id { get; set; }
            public long? MetadataMapId { get; set; }
            public FileSignature.MetadataSources MetadataSource { get; set; }
            public long Index { get; set; }
            public string Alpha
            {
                get
                {
                    if (string.IsNullOrEmpty(Name) == false)
                    {
                        string firstLetter = Name.Substring(0, 1).ToUpper();
                        if (char.IsLetter(firstLetter[0]))
                        {
                            return firstLetter;
                        }
                        else
                        {
                            return "#";
                        }
                    }
                    else
                    {
                        return "#";
                    }
                }
            }
            public string Name { get; set; }
            public string NameThe
            {
                get
                {
                    // if Name starts with "The ", move it to the end
                    if (Name.StartsWith("The ", StringComparison.OrdinalIgnoreCase))
                    {
                        return Name.Substring(4) + ", The";
                    }
                    else
                    {
                        return Name;
                    }
                }
            }
            public List<string> AlternateNames { get; set; }
            public string Slug { get; set; }
            public string Summary { get; set; }
            public double? TotalRating { get; set; }
            public int? TotalRatingCount { get; set; }
            public bool HasSavedGame { get; set; } = false;
            public bool IsFavourite { get; set; } = false;
            public List<string> Genres { get; set; }
            public List<string> Themes { get; set; }
            public List<string> Players { get; set; }
            public List<string> Perspectives { get; set; }
            public DateTimeOffset? FirstReleaseDate { get; set; }
            public object Cover { get; set; }
            public List<long> Artworks { get; set; }
            public List<long> Screenshots { get; set; }
            public List<AgeRating> AgeRatings { get; set; }
            public AgeGroups.AgeRestrictionGroupings? AgeGroup { get; set; }
        }
    }
}