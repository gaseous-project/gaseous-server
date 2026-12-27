namespace gaseous_server.Models.ScreenScraper
{
    /// <summary>
    /// Represents a game item for the ScreenScraper API, containing various properties such as ID, ROM ID, names in different regions, and other metadata fields. This class is used to deserialize game data from the ScreenScraper API responses, allowing for structured access to detailed information about games based on their ROM hashes or IDs. The properties include identifiers, names in different regions, developer and publisher information, player counts, ratings, and classifications, providing a comprehensive representation of a game as returned by the ScreenScraper API.
    /// </summary>
    public class ssGameDate
    {
        /// <summary>
        /// Region associated with the release date, such as France, Europe, USA, or Japan. This property is used to identify the specific region for which the release date information is relevant, allowing for localized metadata retrieval based on regional differences in game release dates.
        /// </summary>
        public string? region { get; set; }
        /// <summary>
        /// Release date of the game for the associated region, providing information about when the game was released in that specific region. This property allows for structured access to release date information based on regional differences, enabling the application to present accurate metadata about game releases across different regions as returned by the ScreenScraper API.
        /// </summary>
        public string? date { get; set; }
    }
}