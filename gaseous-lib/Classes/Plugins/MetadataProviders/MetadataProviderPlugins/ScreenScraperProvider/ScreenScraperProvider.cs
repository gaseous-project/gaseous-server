using System.Data;
using gaseous_server.Classes.Plugins.MetadataProviders.MetadataProviderPlugins.ScreenScraperProvider.Classes;
using gaseous_server.Classes.Plugins.MetadataProviders.MetadataTypes;
using gaseous_server.Models.ScreenScraper;

namespace gaseous_server.Classes.Plugins.MetadataProviders.ScreenScraperProvider
{
    /// <summary>
    /// Provides metadata from the ScreenScraper API.
    /// </summary>
    public class Provider : IMetadataProvider
    {
        /// <inheritdoc/>
        public string Name => "ScreenScraper";

        /// <inheritdoc/>
        public FileSignature.MetadataSources SourceType => FileSignature.MetadataSources.ScreenScraper;

        /// <inheritdoc/>
        public Storage Storage { get; set; } = new Storage(FileSignature.MetadataSources.ScreenScraper);

        /// <inheritdoc/>
        public IProxyProvider? ProxyProvider { get => null; set => throw new NotImplementedException(); }

        /// <summary>
        /// Gets or sets the settings for the ScreenScraper provider.
        /// Required settings:
        /// - "ClientID": The client ID for accessing the ScreenScraper API. Provided by the user.
        /// - "ClientSecret": The client secret for accessing the ScreenScraper API. Provided by the user.
        /// - "DevClientID": The developer client ID for accessing the ScreenScraper API. Provided by the developer.
        /// - "DevClientSecret": The developer client secret for accessing the ScreenScraper API. Provided by the developer.
        /// </summary>
        public Dictionary<string, object>? Settings
        {
            get
            {
                return _settings;
            }
            set
            {
                _settings = value;
                if (value != null)
                {
                    if (_settings.TryGetValue("ClientID", out var clientId))
                        ScreenScraperClient.ClientId = clientId as string;
                    if (_settings.TryGetValue("ClientSecret", out var clientSecret))
                        ScreenScraperClient.ClientSecret = clientSecret as string;
                    if (_settings.TryGetValue("DevClientID", out var devClientId))
                        ScreenScraperClient.DevClientId = devClientId as string;
                    if (_settings.TryGetValue("DevClientSecret", out var devClientSecret))
                        ScreenScraperClient.DevSecret = devClientSecret as string;
                    if (_settings.TryGetValue("SoftName", out var softName))
                        ScreenScraperClient.SoftName = softName as string;
                }
            }
        }

        private Dictionary<string, object>? _settings { get; set; }

        /// <inheritdoc/>
        public bool UsesInternet => true;

        /// <inheritdoc/>
        public Task<AgeRating?> GetAgeRatingAsync(long id, bool forceRefresh = false)
        {
            return null;
        }

        /// <inheritdoc/>
        public async Task<AgeRatingCategory?> GetAgeRatingCategoryAsync(long id, bool forceRefresh = false)
        {
            return null;
        }

        /// <inheritdoc/>
        public async Task<AgeRatingContentDescription?> GetAgeRatingContentDescriptionAsync(long id, bool forceRefresh = false)
        {
            return null;
        }

        /// <inheritdoc/>
        public async Task<AgeRatingOrganization?> GetAgeRatingOrganizationAsync(long id, bool forceRefresh = false)
        {
            return null;
        }

        /// <inheritdoc/>
        public async Task<AlternativeName?> GetAlternativeNameAsync(long id, bool forceRefresh = false)
        {
            return null;
        }

        /// <inheritdoc/>
        public async Task<Artwork?> GetArtworkAsync(long id, bool forceRefresh = false)
        {
            return await GetEntityAsync<Artwork>(id, forceRefresh);
        }

        /// <inheritdoc/>
        public async Task<ClearLogo?> GetClearLogoAsync(long id, bool forceRefresh = false)
        {
            return await GetEntityAsync<ClearLogo>(id, forceRefresh);
        }

        /// <inheritdoc/>
        public async Task<Collection?> GetCollectionAsync(long id, bool forceRefresh = false)
        {
            return null;
        }

        /// <inheritdoc/>
        public async Task<Company?> GetCompanyAsync(long id, bool forceRefresh = false)
        {
            return null;
        }

        /// <inheritdoc/>
        public async Task<CompanyLogo?> GetCompanyLogoAsync(long id, bool forceRefresh = false)
        {
            return null;
        }

        /// <inheritdoc/>
        public async Task<Cover?> GetCoverAsync(long id, bool forceRefresh = false)
        {
            return await GetEntityAsync<Cover>(id, forceRefresh);
        }

        /// <inheritdoc/>
        public async Task<ExternalGame?> GetExternalGameAsync(long id, bool forceRefresh = false)
        {
            return null;
        }

        /// <inheritdoc/>
        public async Task<Franchise?> GetFranchiseAsync(long id, bool forceRefresh = false)
        {
            return null;
        }

        /// <inheritdoc/>
        public async Task<Game?> GetGameAsync(long id, bool forceRefresh = false)
        {
            return await GetEntityAsync<Game>(id, forceRefresh);
        }

        /// <inheritdoc/>
        public async Task<GameLocalization?> GetGameLocalizationAsync(long id, bool forceRefresh = false)
        {
            return null;
        }

        /// <inheritdoc/>
        public async Task<GameMode?> GetGameModeAsync(long id, bool forceRefresh = false)
        {
            return null;
        }

        /// <inheritdoc/>
        public async Task<GameVideo?> GetGameVideoAsync(long id, bool forceRefresh = false)
        {
            return await GetEntityAsync<GameVideo>(id, forceRefresh);
        }

        /// <inheritdoc/>
        public async Task<Genre?> GetGenreAsync(long id, bool forceRefresh = false)
        {
            return null;
        }

        /// <inheritdoc/>
        public async Task<InvolvedCompany?> GetInvolvedCompanyAsync(long id, bool forceRefresh = false)
        {
            return null;
        }

        /// <inheritdoc/>
        public async Task<MultiplayerMode?> GetMultiplayerModeAsync(long id, bool forceRefresh = false)
        {
            return null;
        }

        /// <inheritdoc/>
        public async Task<Platform?> GetPlatformAsync(long id, bool forceRefresh = false)
        {
            return await GetEntityAsync<Platform>(id, forceRefresh);
        }

        /// <inheritdoc/>
        public async Task<PlatformLogo?> GetPlatformLogoAsync(long id, bool forceRefresh = false)
        {
            return null;
        }

        /// <inheritdoc/>
        public async Task<PlatformVersion?> GetPlatformVersionAsync(long id, bool forceRefresh = false)
        {
            return null;
        }

        /// <inheritdoc/>
        public async Task<PlayerPerspective?> GetPlayerPerspectiveAsync(long id, bool forceRefresh = false)
        {
            return null;
        }

        /// <inheritdoc/>
        public async Task<Region?> GetRegionAsync(long id, bool forceRefresh = false)
        {
            return null;
        }

        /// <inheritdoc/>
        public async Task<ReleaseDate?> GetReleaseDateAsync(long id, bool forceRefresh = false)
        {
            return null;
        }

        /// <inheritdoc/>
        public async Task<Screenshot?> GetScreenshotAsync(long id, bool forceRefresh = false)
        {
            return await GetEntityAsync<Screenshot>(id, forceRefresh);
        }

        /// <inheritdoc/>
        public async Task<Theme?> GetThemeAsync(long id, bool forceRefresh = false)
        {
            return null;
        }

        /// <inheritdoc/>
        public async Task<Game[]?> SearchGamesAsync(SearchType searchType, long platformId, List<string> searchCandidates)
        {
            return null;
        }

        /// <summary>
        /// Retrieves an image from ScreenScraper.
        /// </summary>
        /// <param name="gameId">The unique identifier of the game the image is associated with.</param>
        /// <param name="url">For ScreenScraper images, this is the image id string.</param>
        /// <param name="imageType">The type of image being retrieved (e.g., Cover, Screenshot).</param>
        /// <returns>A byte array containing the image data, or null if not found.</returns>
        public async Task<byte[]?> GetGameImageAsync(long gameId, string url, ImageType imageType)
        {
            Game game = await GetEntityAsync<Game>(gameId) ?? throw new Exception("Game not found");

            // check the proxy first
            if (ProxyProvider != null)
            {
                if (ProxyProvider.Storage == null)
                {
                    ProxyProvider.Storage = this.Storage;
                }
                var proxyResult = await ProxyProvider.GetGameImageAsync(gameId, url, imageType);
                if (proxyResult != null)
                {
                    return proxyResult;
                }
            }

            // fall back to ScreenScraper direct
            if (Settings != null && Settings["DevClientID"] != null && Settings["DevClientSecret"] != null && Settings["ClientID"] != null && Settings["ClientSecret"] != null)
            {
                // get the stored metadata for the requested type
                string ssPlatformId = "";
                string extension = ".png";
                string tableName = "";
                switch (imageType)
                {
                    case ImageType.Artwork:
                        tableName = "Metadata_Artwork";
                        break;

                    case ImageType.Cover:
                        tableName = "Metadata_Cover";
                        break;

                    case ImageType.Screenshot:
                        tableName = "Metadata_Screenshot";
                        break;

                    case ImageType.ClearLogo:
                        tableName = "Metadata_ClearLogo";
                        break;
                    default:
                        throw new ArgumentOutOfRangeException(nameof(imageType), $"Unsupported image type: {imageType}");
                }

                // get the platformId from the database
                string sql = $"SELECT Url FROM {tableName} WHERE Game = @gameid AND ImageId = @url";
                Database db = new Database(Database.databaseType.MySql, Config.DatabaseConfiguration.ConnectionString);
                DataTable dt = await db.ExecuteCMDAsync(sql, new Dictionary<string, object>
                {
                    { "@gameid", gameId },
                    { "@url", url }
                });

                if (dt.Rows.Count == 0)
                {
                    return null;
                }

                // extract the Url, and then extract the systemeid query parameter from it
                string urlFromDb = dt.Rows[0]["Url"].ToString();
                var queryParams = System.Web.HttpUtility.ParseQueryString(new Uri(urlFromDb).Query);
                ssPlatformId = queryParams["systemeid"];

                if (String.IsNullOrWhiteSpace(ssPlatformId))
                {
                    return null;
                }

                string imageDirectory = Path.Combine(Config.LibraryConfiguration.LibraryMetadataDirectory_GameBundles(SourceType, gameId), imageType.ToString().ToLowerInvariant());
                string directImagePath = Path.Join(imageDirectory, url + extension);

                if (File.Exists(directImagePath))
                {
                    return await File.ReadAllBytesAsync(directImagePath);
                }

                if (!Directory.Exists(imageDirectory))
                {
                    Directory.CreateDirectory(imageDirectory);
                }

                byte[] imageBytes = await ScreenScraperClient.GetMedia(ssPlatformId, gameId.ToString(), url, "");

                if (imageBytes != null && imageBytes.Length > 0)
                {
                    await File.WriteAllBytesAsync(directImagePath, imageBytes);
                    return imageBytes;
                }
            }

            return null;
        }

        private static List<Storage.CacheStatus> forceLoadStatuses = new List<Storage.CacheStatus>
        {
            Storage.CacheStatus.NotPresent
        };

        /// <summary>
        /// Generic method to get an entity by endpoint and ID.
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <param name="id"></param>
        /// <param name="forceRefresh"></param>
        /// <returns></returns>
        private async Task<T?> GetEntityAsync<T>(long id, bool forceRefresh = false) where T : class
        {
            if (id == 0)
            {
                return null;
            }

            T? metadata = Activator.CreateInstance(typeof(T)) as T;

            // get name of type for storage purposes
            string typeName = typeof(T).Name;

            var cacheStatus = await Storage.GetCacheStatusAsync(typeName, id);

            // expired content is only refreshed by the background refresh process
            bool refreshExpired = cacheStatus == Storage.CacheStatus.Expired && MetadataRefreshScope.RefreshExpired;
            if (forceLoadStatuses.Contains(cacheStatus) || forceRefresh || refreshExpired)
            {
                try
                {
                    // check proxy provider if defined
                    if (ProxyProvider != null)
                    {
                        if (ProxyProvider.Storage == null)
                        {
                            ProxyProvider.Storage = this.Storage;
                        }
                        var proxyResult = await ProxyProvider.GetEntityAsync<T>("", id);
                        if (proxyResult != null)
                        {
                            // save to storage
                            await Storage.StoreCacheValue<T>(proxyResult);

                            return proxyResult;
                        }
                    }

                    // fall back to direct ScreenScraper API call if no proxy provider available
                    if (Settings != null && (Settings["DevClientID"] != null && Settings["DevClientSecret"] != null && Settings["ClientID"] != null && Settings["ClientSecret"] != null))
                    {
                        // call the ScreenScraper API directly
                        switch (typeof(T).Name)
                        {
                            case "Game":
                                var game = await gaseous_server.Classes.Plugins.MetadataProviders.MetadataProviderPlugins.ScreenScraperProvider.Classes.ScreenScraperClient.GetGameAsync(id);
                                if (game != null)
                                {
                                    T? requestedGame = null;

                                    // create new ScreenScraper game objects
                                    Game? igdbGame = new Game();
                                    Cover? igdbCover = null;
                                    List<Genre> igdbGenre = new List<Genre>();
                                    List<GameVideo> igdbVideo = new List<GameVideo>();
                                    List<Artwork> igdbArtwork = new List<Artwork>();
                                    List<ClearLogo> igdbClearLogo = new List<ClearLogo>();
                                    List<Screenshot> igdbScreenshot = new List<Screenshot>();

                                    // set game sub-objects to avoid null references
                                    igdbGame.Genres = new List<long>();
                                    igdbGame.Videos = new List<long>();
                                    igdbGame.Artworks = new List<long>();
                                    igdbGame.ClearLogo = new List<long>();
                                    igdbGame.Screenshots = new List<long>();

                                    // process images
                                    if (game.medias != null)
                                    {
                                        // define the regions for which cover images should be considered
                                        string[] coverRegions = new string[] { "wor", "us" };

                                        // define the regions for which clear logos should be considered
                                        string[] clearLogoRegions = new string[] { "wor", "us" };

                                        // define the regions for which screenshots should be considered
                                        string[] screenshotRegions = new string[] { "wor", "us" };

                                        // media items not matching the defined regions will be ignored

                                        foreach (var media in game.medias)
                                        {
                                            // remove the query values that contain sensitive information
                                            Uri mediaUri = new Uri(media.url);
                                            string[] mediaQueryKeysToSanitize = new string[] { "devid", "devpassword", "ssid", "sspassword", "softname" };
                                            var query = System.Web.HttpUtility.ParseQueryString(mediaUri.Query);
                                            foreach (var key in query.AllKeys)
                                            {
                                                if (key != null && mediaQueryKeysToSanitize.Contains(key))
                                                {
                                                    query.Remove(key);
                                                }
                                            }
                                            var sanitizedUri = new UriBuilder(mediaUri)
                                            {
                                                Query = query.ToString()
                                            }.Uri;

                                            // screenscraper doesn't provide id's for media items - we need to create a unique identifier for each media item, preferably based on the sanitized URL to ensure uniqueness and reproducibility
                                            // compute the SHA256 hash of the sanitized URI once, then derive a 53-bit ID by masking the lower 53 bits - this fits within JavaScript's Number.MAX_SAFE_INTEGER (2^53 - 1) so IDs can be safely consumed by the frontend without precision loss
                                            byte[] hashBytes = System.Security.Cryptography.SHA256.Create().ComputeHash(System.Text.Encoding.UTF8.GetBytes(sanitizedUri.ToString()));
                                            long mediaIdLong = BitConverter.ToInt64(hashBytes, 0) & 0x000FFFFFFFFFFFFF;

                                            string mediaName = query["media"] ?? mediaIdLong.ToString();

                                            switch (media.type)
                                            {
                                                case "ss":
                                                case "sstitle":
                                                    // skip media items not matching the defined regions, unless the region is null or empty
                                                    if (!String.IsNullOrWhiteSpace(media.region) && !screenshotRegions.Contains(media.region))
                                                        continue;

                                                    // screenshots
                                                    var screenshot = new Screenshot
                                                    {
                                                        Id = mediaIdLong,
                                                        ImageId = mediaName,
                                                        Url = sanitizedUri.ToString(),
                                                        Game = (long)game.id,
                                                        SourceType = FileSignature.MetadataSources.ScreenScraper
                                                    };

                                                    igdbScreenshot.Add(screenshot);
                                                    await Storage.StoreCacheValue<Screenshot>(screenshot);
                                                    igdbGame.Screenshots.Add((long)screenshot.Id);
                                                    break;
                                                case "fanart":
                                                    var fanart = new Artwork
                                                    {
                                                        Id = mediaIdLong,
                                                        ImageId = mediaName,
                                                        Url = sanitizedUri.ToString(),
                                                        Game = (long)game.id,
                                                        SourceType = FileSignature.MetadataSources.ScreenScraper
                                                    };

                                                    igdbArtwork.Add(fanart);
                                                    await Storage.StoreCacheValue<Artwork>(fanart);
                                                    igdbGame.Artworks.Add((long)fanart.Id);
                                                    break;
                                                case "wheel":
                                                    // skip media items not matching the defined regions, unless the region is null or empty
                                                    if (!String.IsNullOrWhiteSpace(media.region) && !clearLogoRegions.Contains(media.region))
                                                        continue;

                                                    var wheel = new ClearLogo
                                                    {
                                                        Id = mediaIdLong,
                                                        ImageId = mediaName,
                                                        Url = sanitizedUri.ToString(),
                                                        Game = (long)game.id,
                                                        SourceType = FileSignature.MetadataSources.ScreenScraper
                                                    };

                                                    igdbClearLogo.Add(wheel);
                                                    await Storage.StoreCacheValue<ClearLogo>(wheel);
                                                    igdbGame.ClearLogo.Add((long)wheel.Id);
                                                    break;

                                                case "box-2D":
                                                    // skip media items not matching the defined regions, unless the region is null or empty
                                                    if ((!String.IsNullOrWhiteSpace(media.region) && !coverRegions.Contains(media.region)) || igdbCover != null)
                                                        continue;

                                                    var box2D = new Cover
                                                    {
                                                        Id = mediaIdLong,
                                                        ImageId = mediaName,
                                                        Url = sanitizedUri.ToString(),
                                                        Game = (long)game.id,
                                                        SourceType = FileSignature.MetadataSources.ScreenScraper
                                                    };

                                                    igdbCover = box2D;
                                                    await Storage.StoreCacheValue<Cover>(box2D);
                                                    igdbGame.Cover = (long)box2D.Id;
                                                    break;

                                                case "video-normalized":
                                                    var video = new GameVideo
                                                    {
                                                        Id = mediaIdLong,
                                                        Name = "Gameplay Video",
                                                        VideoId = sanitizedUri.ToString(),
                                                        Game = (long)game.id,
                                                        SourceType = FileSignature.MetadataSources.ScreenScraper
                                                    };

                                                    igdbVideo.Add(video);
                                                    await Storage.StoreCacheValue<GameVideo>(video);
                                                    igdbGame.Videos.Add((long)video.Id);
                                                    break;
                                            }
                                        }
                                    }

                                    // process genres
                                    if (game.genres != null)
                                    {
                                        foreach (var genre in game.genres)
                                        {
                                            Genre igdbGenreItem = new Genre
                                            {
                                                Id = long.Parse(genre.id),
                                                Name = genre.noms?.FirstOrDefault(n => n.langue == "en")?.text ?? string.Empty,
                                                SourceType = FileSignature.MetadataSources.ScreenScraper
                                            };

                                            if (String.IsNullOrWhiteSpace(igdbGenreItem.Name))
                                                continue;
                                            igdbGenre.Add(igdbGenreItem);
                                            await Storage.StoreCacheValue<Genre>(igdbGenreItem);
                                            igdbGame.Genres.Add((long)igdbGenreItem.Id);
                                        }
                                    }

                                    // populate the game object
                                    igdbGame.Id = game.id;
                                    igdbGame.Name = game.noms?.FirstOrDefault(n => n.region == "wor" || n.region == "us" || n.region == "eu")?.text ?? string.Empty;
                                    igdbGame.Summary = game.synopsis?.FirstOrDefault(d => d.langue == "wor" || d.langue == "us" || d.langue == "eu")?.text ?? string.Empty;
                                    igdbGame.Slug = string.Join("-", igdbGame.Name.Trim().ToLower().Replace(" ", "-").Split(Common.GetInvalidFileNameChars())) + "-" + igdbGame.Id;
                                    igdbGame.SourceType = FileSignature.MetadataSources.ScreenScraper;

                                    if (!String.IsNullOrWhiteSpace(igdbGame.Name))
                                    {
                                        _ = Storage.StoreCacheValue<Game>(igdbGame);

                                        requestedGame = (T)(object)igdbGame;

                                        return requestedGame;
                                    }
                                }
                                break;
                            case "Platform":
                                var platform = await gaseous_server.Classes.Plugins.MetadataProviders.MetadataProviderPlugins.ScreenScraperProvider.Classes.ScreenScraperClient.GetPlatformsAsync();
                                if (platform != null)
                                {
                                    T? requestedPlatform = null;
                                    // save all platforms to storage
                                    foreach (var p in platform)
                                    {
                                        // convert ssPlatform to Platform
                                        Platform convertedPlatform = new Platform
                                        {
                                            Id = p.id,
                                            Name = p.noms.FirstOrDefault(n => n.Key == "nom_us" || n.Key == "nom_eu").Value ?? string.Empty,
                                            SourceType = FileSignature.MetadataSources.ScreenScraper
                                        };
                                        if (!String.IsNullOrWhiteSpace(convertedPlatform.Name))
                                        {
                                            // save the converted platform to storage
                                            _ = Storage.StoreCacheValue<Platform>(convertedPlatform);
                                        }

                                        if (requestedPlatform == null && p.id == id)
                                        {
                                            requestedPlatform = (T)(object)convertedPlatform;
                                        }
                                    }
                                    return requestedPlatform;
                                }
                                break;
                            default:
                                T? requestedItem = await Storage.GetCacheValue<T>(metadata, "id", id);
                                if (requestedItem != null)
                                {
                                    return requestedItem;
                                }
                                break;
                        }
                    }
                }
                catch (Exception ex)
                {
                    Logging.LogKey(Logging.LogType.Warning, Logging.LogMessage.IGDBProvider_retrieve_failed, new[] { typeName, id.ToString(), ex.Message }, ex);
                }

                if (cacheStatus == Storage.CacheStatus.Expired)
                {
                    // if the cache is expired and we failed to refresh, return the expired value if it exists
                    T? expiredItem = await Storage.GetCacheValue<T>(metadata, "id", id);
                    if (expiredItem != null)
                    {
                        return expiredItem;
                    }
                }
            }
            else
            {
                // load from storage
                T? cachedItem = await Storage.GetCacheValue<T>(metadata, "id", id);

                if (cachedItem != null)
                {
                    return cachedItem;
                }
            }

            return null;
        }
    }
}