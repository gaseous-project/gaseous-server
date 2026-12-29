using gaseous_server.Classes;

namespace gaseous_server.Models.ScreenScraper
{
    /// <summary>
    /// Represents a game item for the ScreenScraper API, providing a method to construct the API endpoint URL for retrieving game information based on either the game ID or ROM hashes (MD5 and SHA1). This class is used to generate the correct endpoint for fetching game metadata from the ScreenScraper API, allowing for flexible searching by either ID or hash values. The method ensures that the necessary parameters are provided and constructs the appropriate URL for the API request.
    /// </summary>
    public class GameItem
    {
        /// <summary>
        /// Constructs the ScreenScraper API endpoint URL for retrieving game information based on the provided ID or ROM hashes (MD5 and SHA1). If an ID is provided, it constructs the endpoint using the ID. If no ID is provided, it requires both MD5 and SHA1 hashes to construct the endpoint for searching by hash. This method ensures that the correct endpoint is generated based on the available information for retrieving game metadata from the ScreenScraper API.
        /// </summary>
        /// <param name="id">The ID of the game to retrieve information for.</param>
        /// <param name="md5hash">The MD5 hash of the game's ROM.</param>
        /// <param name="sha1hash">The SHA1 hash of the game's ROM.</param>
        /// <returns>The constructed ScreenScraper API endpoint URL.</returns>
        /// <exception cref="ArgumentException">Thrown when neither ID nor valid hashes are provided.</exception>
        public static string Endpoint(string SoftName, string DevClientId, string DevSecret, string ClientId, string ClientSecret, long? id = null, string? md5hash = null, string? sha1hash = null)
        {
            // if we have an ID, we can construct the endpoint directly
            if (id.HasValue)
            {
                return $"https://api.screenscraper.fr/api2/jeuInfos.php?devid={DevClientId}&devpassword={DevSecret}&softname={SoftName}&output=json&ssid={ClientId}&sspassword={ClientSecret}&gameid={id.Value}";
            }

            // if we don't have an ID, we need to search by hash, either MD5 or SHA1 (or both) must be provided
            if (String.IsNullOrEmpty(md5hash) && String.IsNullOrEmpty(sha1hash))
            {
                throw new ArgumentException("Both MD5 and SHA1 hashes must be provided to construct the ScreenScraper game endpoint.");
            }
            else if (!String.IsNullOrEmpty(md5hash))
            {
                return $"https://api.screenscraper.fr/api2/jeuInfos.php?devid={DevClientId}&devpassword={DevSecret}&softname={SoftName}&output=json&ssid={ClientId}&sspassword={ClientSecret}&md5={md5hash}";
            }
            else if (!String.IsNullOrEmpty(sha1hash))
            {
                return $"https://api.screenscraper.fr/api2/jeuInfos.php?devid={DevClientId}&devpassword={DevSecret}&softname={SoftName}&output=json&ssid={ClientId}&sspassword={ClientSecret}&sha1={sha1hash}";
            }
            else
            {
                throw new ArgumentException("At least one of MD5 or SHA1 hash must be provided to construct the ScreenScraper game endpoint.");
            }
        }

        /// <summary>
        /// Standard header for ScreenScraper API responses, containing information about the API version, request time, command requested, success status, and any error messages. This header is included in the user information response to provide context about the API request and response.
        /// </summary>
        public ssHeader? header { get; set; }

        /// <summary>
        /// Contains information about the ScreenScraper API servers and the user, including API usage and rate limit information, as well as detailed information about the game retrieved from the API. This information is used to manage API rate limits effectively by tracking how many calls have been made and when the limits will reset, while also providing structured access to comprehensive game metadata based on the data returned by the ScreenScraper API. The server information provides insights into the current load on the API servers, while the user information tracks the API usage for the specific user account, allowing the application to avoid exceeding the limits and ensure smooth operation. The game information includes various metadata fields such as names, developer, publisher, player counts, ratings, classifications, release dates, genres, modes, franchises, and associated media, enabling the application to manage and present metadata effectively based on the detailed information provided for each game.
        /// </summary>
        public GameInfoResponse? response { get; set; }

        /// <summary>
        /// Represents the response from the ScreenScraper API when fetching game information, including server status, user API usage details, and comprehensive game metadata. This class is used to deserialize the JSON response from the API and provides structured access to the server, user, and game information needed to manage API rate limits effectively while also providing detailed metadata about the game as returned by the ScreenScraper API.
        /// </summary>
        public class GameInfoResponse
        {
            /// <summary>
            /// Information about the ScreenScraper API servers, including CPU usage, thread counts, and API access details. This information helps gauge the current load on the API servers and can be used to make informed decisions about when to make API calls to avoid overloading the servers.
            /// </summary>
            public ssServeurs? serveurs { get; set; }
            /// <summary>
            /// Information about the ScreenScraper API user, including API usage and rate limit details. This information is crucial for managing API rate limits effectively by tracking how many calls have been made and when the limits will reset, allowing the application to avoid exceeding the limits and ensure smooth operation.
            /// </summary>
            public ssUser? ssuser { get; set; }
            /// <summary>
            /// Detailed information about the game retrieved from the ScreenScraper API, including various metadata fields such as names, developer, publisher, player counts, ratings, classifications, release dates, genres, modes, franchises, and associated media. This property allows for structured access to comprehensive game information based on the data returned by the ScreenScraper API, enabling the application to manage and present metadata effectively based on the detailed information provided for each game.
            /// </summary>
            public ssGame? jeu { get; set; }
        }
    }
}