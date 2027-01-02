using gaseous_server.Models.ScreenScraper;
using HasheousClient.WebApp;
using Newtonsoft.Json;

namespace gaseous_server.Classes.Plugins.MetadataProviders.MetadataProviderPlugins.ScreenScraperProvider.Classes
{
    /// <summary>
    /// Provides a client for interacting with the ScreenScraper API, including managing API rate limits and fetching user information.
    /// </summary>
    public static class ScreenScraperClient
    {
        /// <summary>
        /// Gets or sets the developer client ID for the ScreenScraper API.
        /// </summary>
        public static string DevClientId { get; set; }

        /// <summary>
        /// Gets or sets the developer secret for the ScreenScraper API.
        /// </summary>
        public static string DevSecret { get; set; }

        /// <summary>
        /// Gets or sets the software name for the ScreenScraper API.
        /// </summary>
        public static string SoftName { get; set; }

        /// <summary>
        /// Gets or sets the client ID for the ScreenScraper API.
        /// </summary>
        public static string ClientId { get; set; }

        /// <summary>
        /// Gets or sets the client secret for the ScreenScraper API.
        /// </summary>
        public static string ClientSecret { get; set; }

        /// <summary>
        /// Tracks the last time user information was fetched from the ScreenScraper API to manage API rate limits.
        /// </summary>
        private static DateTime lastUserInfoFetchTime = DateTime.UtcNow.AddHours(-10);

        /// <summary>
        /// Defines the interval in minutes for fetching user information from the ScreenScraper API to check API rate limits.
        /// </summary>
        private static int userInfoFetchIntervalMinutes = 60;

        /// <summary>
        /// Tracks the number of API calls made to the ScreenScraper API to manage API rate limits. Resets to 0 when user information is fetched to check the remaining API calls and reset time. This counter is incremented with each API call made to the ScreenScraper API, and it helps ensure that the application does not exceed the daily limit of 10000 calls. 
        /// </summary>
        private static int apiCallCount = 0;

        /// <summary>
        /// Tracks the number of failed match API calls made to the ScreenScraper API to manage API rate limits. Resets to 0 when user information is fetched to check the remaining API calls and reset time. This counter is incremented with each failed match API call (e.g., when a ROM hash lookup returns a 404 Not Found) made to the ScreenScraper API, and it helps ensure that the application does not exceed the daily limit of 2000 failed calls, which could lead to temporary blocking of the API access. By tracking both successful and failed API calls, the application can better manage its usage of the ScreenScraper API and avoid hitting rate limits.
        /// </summary>
        private static int apiFailedCallCount = 0;

        /// <summary>
        /// Defines the threshold percentage of API calls used to stop making API calls.
        /// </summary>
        private static int maxApiCallsThresholdPercentage = 95;

        /// <summary>
        /// Defines the delay in minutes to wait before retrying API calls after exceeding the API call limit. This delay is used when the application detects that it has approached or exceeded the API call limits based on the user information fetched from the ScreenScraper API. By implementing this delay, the application can avoid making further API calls that would be rejected due to rate limits and can instead wait until the limits are reset before resuming API interactions.
        /// </summary>
        private static int exceededAPICallDelayMinutes = 60;

        /// <summary>
        /// HTTP communications handler for making API requests.
        /// </summary>
        private static readonly HTTPComms comms = new HTTPComms();

        private static ssUser? _userItem = null;

        /// <summary>
        /// Stores the user information retrieved from the ScreenScraper API, including the number of API calls used and the time until the next reset. This information is used to manage API rate limits by tracking how many calls have been made and when the limits will reset. The user information is fetched at regular intervals defined by <see cref="userInfoFetchIntervalMinutes"/> to ensure that the application has up-to-date information on API usage and can avoid exceeding the limits.
        /// </summary>
        private static ssUser? userItem
        {
            get
            {
                if (_userItem == null || DateTime.UtcNow - lastUserInfoFetchTime >= TimeSpan.FromMinutes(userInfoFetchIntervalMinutes))
                {
                    // Fetch user information from the ScreenScraper API
                    _userItem = FetchUserInfo().Result;
                }
                return _userItem;
            }
        }

        private static async Task<ssUser?> FetchUserInfo()
        {
            if (DevClientId == null || DevSecret == null || ClientId == null || ClientSecret == null)
            {
                // not configured properly, cannot fetch user info
                return null;
            }

            // fetch user info from ScreenScraper API
            try
            {
                // request the raw JSON string so that Newtonsoft can perform the tolerant deserialization
                var fullUserItemResponse = await comms.SendRequestAsync<string>(HTTPComms.HttpMethod.GET, new Uri(UserItem.Endpoint(SoftName, DevClientId, DevSecret, ClientId, ClientSecret)));
                string rawJson = fullUserItemResponse.Body ?? string.Empty;
                UserItem fullUserItem = JsonConvert.DeserializeObject<UserItem>(rawJson);

                lastUserInfoFetchTime = DateTime.UtcNow;
                apiCallCount = 0; // reset API call count after fetching user info

                return fullUserItem.response.ssuser; // update the user information with the latest data from the API response
            }
            catch (Exception ex)
            {
                // Unable to determine remaining quota - treat as rate-limited to be safe.
                Logging.LogKey(Logging.LogType.Critical, Logging.LogMessage.apiconnection_screenscraper_failed_fetching_userinfo, [ex.Message]);

                throw new MetadataRateLimitException(
                    $"ScreenScraper: could not fetch user info to check API limits: {ex.Message}",
                    DateTime.UtcNow.AddMinutes(userInfoFetchIntervalMinutes));
            }
        }

        /// <summary>
        /// Checks if the API call limits are approaching their threshold.
        /// </summary>
        /// <returns>True if the API call limits are within the safe threshold, false if approaching the limit.</returns>
        private static bool CheckAPILimits()
        {
            // check if we are approaching the API call limit
            if (userItem != null)
            {
                int maxRequestsPerDay = int.TryParse(userItem.maxrequestsperday, out int maxReq) ? maxReq : 10000; // default to 10000
                int requestsToday = int.TryParse(userItem.requeststoday, out int reqToday) ? reqToday : 0;
                int maxAllowedRequests = (int)(maxRequestsPerDay * (maxApiCallsThresholdPercentage / 100.0));
                int requestsTotal = requestsToday + apiCallCount;
                if (requestsTotal >= maxAllowedRequests)
                {
                    Logging.LogKey(Logging.LogType.Warning, Logging.LogMessage.apiconnection_screenscraper_approaching_api_call_limit, [requestsTotal.ToString(), maxAllowedRequests.ToString()]);
                    return false;
                }

                int maxFailedRequestsPerDay = int.TryParse(userItem.maxrequestskoperday, out int maxFailedReq) ? maxFailedReq : 2000; // default to 2000
                int failedRequestsToday = int.TryParse(userItem.requestskotoday, out int failedReqToday) ? failedReqToday : 0;
                int maxAllowedFailedRequests = (int)(maxFailedRequestsPerDay * (maxApiCallsThresholdPercentage / 100.0));
                int failedRequestsTotal = failedRequestsToday + apiFailedCallCount;
                if (failedRequestsTotal >= maxAllowedFailedRequests)
                {
                    Logging.LogKey(Logging.LogType.Warning, Logging.LogMessage.apiconnection_screenscraper_approaching_api_call_limit, [failedRequestsTotal.ToString(), maxAllowedFailedRequests.ToString()]);
                    return false;
                }
            }
            return true;
        }

        /// <summary>
        /// Retrieves the list of platforms from the ScreenScraper API.
        /// </summary>
        /// <returns>A list of platforms retrieved from the API, or an empty list if the request fails.</returns>
        public static async Task<List<ssPlatform>> GetPlatformsAsync()
        {
            if (CheckAPILimits() == false)
                return new List<ssPlatform>();

            List<ssPlatform> response = new List<ssPlatform>();

            try
            {
                string platformUrl = PlatformItem.Endpoint(SoftName, DevClientId, DevSecret, ClientId, ClientSecret);
                // request the raw JSON string so that Newtonsoft can perform the tolerant deserialization
                var apiHttpResponse = await comms.SendRequestAsync<string>(HTTPComms.HttpMethod.GET, new Uri(platformUrl));
                PlatformItem apiResponse = apiHttpResponse?.Body != null ? JsonConvert.DeserializeObject<PlatformItem>(apiHttpResponse.Body) : null;
                apiCallCount++; // increment API call count after making the call

                if (apiResponse != null && apiResponse.response != null && apiResponse.response.systemes != null)
                {
                    response = apiResponse.response.systemes;

                    return response;
                }
            }
            catch (Exception ex)
            {
                // log the error and return no match
                Logging.LogKey(Logging.LogType.Critical, Logging.LogMessage.apiconnection_screenscraper_failed_to_fetch_data, [ex.Message]);
            }

            return new List<ssPlatform>();
        }

        public static async Task<ssGame> GetGameAsync(long gameId)
        {
            string gameUrl = GameItem.Endpoint(SoftName, DevClientId, DevSecret, ClientId, ClientSecret, gameId);
            return await GetGameFromUri(new Uri(gameUrl));
        }

        public static async Task<ssGame> GetGameAsync(string md5Hash, string sha1Hash)
        {
            string gameUrl = GameItem.Endpoint(SoftName, DevClientId, DevSecret, ClientId, ClientSecret, null, md5Hash, sha1Hash);
            return await GetGameFromUri(new Uri(gameUrl));
        }

        private static async Task<ssGame> GetGameFromUri(Uri gameUri)
        {
            if (CheckAPILimits() == false)
                return null;

            ssGame response = null;

            try
            {
                // request the raw JSON string so that Newtonsoft can perform the tolerant deserialization
                var apiHttpResponse = await comms.SendRequestAsync<string>(HTTPComms.HttpMethod.GET, gameUri);
                GameItem apiResponse = apiHttpResponse?.Body != null ? JsonConvert.DeserializeObject<GameItem>(apiHttpResponse.Body) : null;
                apiCallCount++; // increment API call count after making the call

                if (apiResponse != null && apiResponse.response != null && apiResponse.response.jeu != null)
                {
                    response = apiResponse.response.jeu;
                    return response;
                }
            }
            catch (Exception ex)
            {
                // log the error and return no match
                Logging.LogKey(Logging.LogType.Critical, Logging.LogMessage.apiconnection_screenscraper_failed_to_fetch_data, [ex.Message]);
            }

            return null;
        }

        public static async Task<byte[]> GetMedia(string SystemId, string GameId, string Media, string MediaType)
        {
            if (CheckAPILimits() == false)
                return null;

            try
            {
                Uri mediaUri = new Uri(ssMedia.Endpoint(SoftName, DevClientId, DevSecret, ClientId, ClientSecret, long.Parse(GameId), long.Parse(SystemId), Media, MediaType));
                var response = await comms.SendRequestAsync<byte[]>(HTTPComms.HttpMethod.GET, mediaUri);
                apiCallCount++; // increment API call count after making the call

                if (response != null && response.Body != null)
                {
                    return response.Body;
                }
            }
            catch (Exception ex)
            {
                Logging.LogKey(Logging.LogType.Critical, Logging.LogMessage.apiconnection_screenscraper_failed_to_fetch_data, [ex.Message]);
            }

            return null;
        }
    }
}