using gaseous_server.Classes;

namespace gaseous_server.Models.ScreenScraper
{
    public class PlatformItem
    {
        /// <summary>
        /// Gets the ScreenScraper API endpoint URL for retrieving platform information, which returns a list of all platforms available in the ScreenScraper database. Since the ScreenScraper API does not support server-side filtering for platforms, this endpoint retrieves all platforms, and any necessary filtering must be done client-side based on the data returned by the API. This method constructs the endpoint URL using the client ID and secret from the configuration settings, allowing for authenticated access to the ScreenScraper API to fetch platform metadata.
        /// </summary>
        public static string Endpoint(string SoftName, string DevClientId, string DevSecret, string ClientId, string ClientSecret)
        {
            // ScreenScraper's endpoint for platform metadata returns ALL platforms with no server side filtering
            return $"https://api.screenscraper.fr/api2/systemesListe.php?devid={DevClientId}&devpassword={DevSecret}&softname={SoftName}&output=json&ssid={ClientId}&sspassword={ClientSecret}";
        }

        /// <summary>
        /// Standard header for ScreenScraper API responses, containing information about the API version, request time, command requested, success status, and any error messages. This header is included in the user information response to provide context about the API request and response.
        /// </summary>
        public ssHeader? header { get; set; }

        /// <summary>
        /// Contains information about the ScreenScraper API servers and the user, including API usage and rate limit information, as well as detailed information about the platforms retrieved from the API. This information is used to manage API rate limits effectively by tracking how many calls have been made and when the limits will reset, while also providing structured access to comprehensive platform metadata based on the data returned by the ScreenScraper API. The server information provides insights into the current load on the API servers, while the user information tracks the API usage for the specific user account, allowing the application to avoid exceeding the limits and ensure smooth operation. The platform information includes various metadata fields such as platform names, release dates, manufacturers, and other relevant details, enabling the application to manage and present metadata effectively based on the detailed information provided for each platform.
        /// </summary>
        public PlatformInfoResponse? response { get; set; }

        /// <summary>
        /// Represents the response from the ScreenScraper API when fetching platform information, including server status, user API usage details, and comprehensive platform metadata. This class is used to deserialize the JSON response from the API and provides structured access to the server, user, and platform information needed to manage API rate limits effectively while also providing detailed metadata about the platforms as returned by the ScreenScraper API.
        /// </summary>
        public class PlatformInfoResponse
        {
            /// <summary>
            /// Information about the ScreenScraper API servers, including CPU usage, thread counts, and API access details. This information helps gauge the current load on the API servers and can be used to make informed decisions about when to make API calls to avoid overloading the servers.
            /// </summary>
            public ssServeurs? serveurs { get; set; }

            /// <summary>
            /// Information about the ScreenScraper API user, including API usage and rate limit details. This information is crucial for managing API rate limits effectively by tracking how many calls have been made and when the limits will reset, allowing the application to avoid exceeding the limits and ensure smooth operation.
            /// </summary>
            public List<ssPlatform>? systemes { get; set; }
        }
    }
}