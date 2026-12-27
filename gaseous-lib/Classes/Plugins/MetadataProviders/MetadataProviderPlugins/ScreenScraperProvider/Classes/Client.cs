using gaseous_server.Models.ScreenScraper;

namespace gaseous_server.Classes.Plugins.MetadataProviders.MetadataProviderPlugins.ScreenScraperProvider.Classes
{
    public class ScreenScraperClient
    {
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
        private static int maxApiCallsThresholdPercentage = 90;

        /// <summary>
        /// Defines the delay in minutes to wait before retrying API calls after exceeding the API call limit. This delay is used when the application detects that it has approached or exceeded the API call limits based on the user information fetched from the ScreenScraper API. By implementing this delay, the application can avoid making further API calls that would be rejected due to rate limits and can instead wait until the limits are reset before resuming API interactions.
        /// </summary>
        private static int exceededAPICallDelayMinutes = 60;

        /// <summary>
        /// Stores the user information retrieved from the ScreenScraper API, including the number of API calls used and the time until the next reset. This information is used to manage API rate limits by tracking how many calls have been made and when the limits will reset. The user information is fetched at regular intervals defined by <see cref="userInfoFetchIntervalMinutes"/> to ensure that the application has up-to-date information on API usage and can avoid exceeding the limits.
        /// </summary>
        private static ssUser? userItem;
    }
}