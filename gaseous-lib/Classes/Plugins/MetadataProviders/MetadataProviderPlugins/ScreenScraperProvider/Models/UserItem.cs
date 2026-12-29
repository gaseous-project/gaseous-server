using gaseous_server.Classes;

namespace gaseous_server.Models.ScreenScraper
{
    /// <summary>
    /// Maps to the ssuser ScreenScraper API object, used to guage how many API calls are being made and to manage the API rate limits by tracking the number of calls made and the time until the next reset.
    /// </summary>
    public class UserItem
    {
        /// <summary>
        /// Gets the ScreenScraper API endpoint URL for retrieving user information, including the client ID and secret from the configuration settings. This endpoint is used to check the API rate limits and usage for the ScreenScraper API.
        /// </summary>
        public static string Endpoint(string SoftName, string DevClientId, string DevSecret, string ClientId, string ClientSecret)
        {
            return $"https://api.screenscraper.fr/api2/ssuserInfos.php?devid={DevClientId}&devpassword={DevSecret}&softname={SoftName}&output=json&ssid={ClientId}&sspassword={ClientSecret}";
        }

        /// <summary>
        /// Standard header for ScreenScraper API responses, containing information about the API version, request time, command requested, success status, and any error messages. This header is included in the user information response to provide context about the API request and response.
        /// </summary>
        public ssHeader? header { get; set; }

        /// <summary>
        /// Contains information about the ScreenScraper API servers and the user, including API usage and rate limit information. This information is used to manage API rate limits effectively by tracking how many calls have been made and when the limits will reset. The server information provides insights into the current load on the API servers, while the user information tracks the API usage for the specific user account, allowing the application to avoid exceeding the limits and ensure smooth operation.
        /// </summary>
        public UserInfoResponse? response { get; set; }

        /// <summary>
        /// Represents the response from the ScreenScraper API when fetching user information, including server status and user API usage details. This class is used to deserialize the JSON response from the API and provides structured access to the server and user information needed to manage API rate limits effectively.
        /// </summary>
        public class UserInfoResponse
        {
            /// <summary>
            /// Information about the ScreenScraper API servers, including CPU usage, thread counts, and API access details. This information helps gauge the current load on the API servers and can be used to make informed decisions about when to make API calls to avoid overloading the servers.
            /// </summary>
            public ssServeurs? serveurs { get; set; }
            /// <summary>
            /// Information about the ScreenScraper API user, including API usage and rate limit details. This information is crucial for managing API rate limits effectively by tracking how many calls have been made and when the limits will reset, allowing the application to avoid exceeding the limits and ensure smooth operation.
            /// </summary>
            public ssUser? ssuser { get; set; }
        }
    }
}