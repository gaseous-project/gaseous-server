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
        /// - "Client Id": The client ID for accessing the ScreenScraper API. Provided by the user.
        /// - "Client Secret": The client secret for accessing the ScreenScraper API. Provided by the user.
        /// - "Developer Id": The developer ID for accessing the ScreenScraper API. Provided by the developer.
        /// - "Developer Secret": The developer secret for accessing the ScreenScraper API. Provided by the developer.
        /// </summary>
        public Dictionary<string, object>? Settings { get; set; }

        /// <inheritdoc/>
        public bool UsesInternet => true;

        public Task<AgeRating?> GetAgeRatingAsync(long id, bool forceRefresh = false)
        {
            throw new NotImplementedException();
        }

        public Task<AgeRatingCategory?> GetAgeRatingCategoryAsync(long id, bool forceRefresh = false)
        {
            throw new NotImplementedException();
        }

        public Task<AgeRatingContentDescription?> GetAgeRatingContentDescriptionAsync(long id, bool forceRefresh = false)
        {
            throw new NotImplementedException();
        }

        public Task<AgeRatingOrganization?> GetAgeRatingOrganizationAsync(long id, bool forceRefresh = false)
        {
            throw new NotImplementedException();
        }

        public Task<AlternativeName?> GetAlternativeNameAsync(long id, bool forceRefresh = false)
        {
            throw new NotImplementedException();
        }

        public Task<Artwork?> GetArtworkAsync(long id, bool forceRefresh = false)
        {
            throw new NotImplementedException();
        }

        public Task<ClearLogo?> GetClearLogoAsync(long id, bool forceRefresh = false)
        {
            throw new NotImplementedException();
        }

        public Task<Collection?> GetCollectionAsync(long id, bool forceRefresh = false)
        {
            throw new NotImplementedException();
        }

        public Task<Company?> GetCompanyAsync(long id, bool forceRefresh = false)
        {
            throw new NotImplementedException();
        }

        public Task<CompanyLogo?> GetCompanyLogoAsync(long id, bool forceRefresh = false)
        {
            throw new NotImplementedException();
        }

        public Task<Cover?> GetCoverAsync(long id, bool forceRefresh = false)
        {
            throw new NotImplementedException();
        }

        public Task<ExternalGame?> GetExternalGameAsync(long id, bool forceRefresh = false)
        {
            throw new NotImplementedException();
        }

        public Task<Franchise?> GetFranchiseAsync(long id, bool forceRefresh = false)
        {
            throw new NotImplementedException();
        }

        public Task<Game?> GetGameAsync(long id, bool forceRefresh = false)
        {
            throw new NotImplementedException();
        }

        public Task<byte[]?> GetGameImageAsync(long gameId, string url, ImageType imageType)
        {
            throw new NotImplementedException();
        }

        public Task<GameLocalization?> GetGameLocalizationAsync(long id, bool forceRefresh = false)
        {
            throw new NotImplementedException();
        }

        public Task<GameMode?> GetGameModeAsync(long id, bool forceRefresh = false)
        {
            throw new NotImplementedException();
        }

        public Task<GameVideo?> GetGameVideoAsync(long id, bool forceRefresh = false)
        {
            throw new NotImplementedException();
        }

        public Task<Genre?> GetGenreAsync(long id, bool forceRefresh = false)
        {
            throw new NotImplementedException();
        }

        public Task<InvolvedCompany?> GetInvolvedCompanyAsync(long id, bool forceRefresh = false)
        {
            throw new NotImplementedException();
        }

        public Task<MultiplayerMode?> GetMultiplayerModeAsync(long id, bool forceRefresh = false)
        {
            throw new NotImplementedException();
        }

        public Task<Platform?> GetPlatformAsync(long id, bool forceRefresh = false)
        {
            throw new NotImplementedException();
        }

        public Task<PlatformLogo?> GetPlatformLogoAsync(long id, bool forceRefresh = false)
        {
            throw new NotImplementedException();
        }

        public Task<PlatformVersion?> GetPlatformVersionAsync(long id, bool forceRefresh = false)
        {
            throw new NotImplementedException();
        }

        public Task<PlayerPerspective?> GetPlayerPerspectiveAsync(long id, bool forceRefresh = false)
        {
            throw new NotImplementedException();
        }

        public Task<Region?> GetRegionAsync(long id, bool forceRefresh = false)
        {
            throw new NotImplementedException();
        }

        public Task<ReleaseDate?> GetReleaseDateAsync(long id, bool forceRefresh = false)
        {
            throw new NotImplementedException();
        }

        public Task<Screenshot?> GetScreenshotAsync(long id, bool forceRefresh = false)
        {
            throw new NotImplementedException();
        }

        public Task<Theme?> GetThemeAsync(long id, bool forceRefresh = false)
        {
            throw new NotImplementedException();
        }

        public Task<Game[]?> SearchGamesAsync(SearchType searchType, long platformId, List<string> searchCandidates)
        {
            throw new NotImplementedException();
        }
    }
}