namespace gaseous_server.Models.ScreenScraper
{
    /// <summary>
    /// Represents a game franchise item for the ScreenScraper API, containing properties such as ID, name, and parent-child relationships between franchises. This class is used to deserialize game franchise data from the ScreenScraper API responses, allowing for structured access to game franchise information associated with games. The properties include identifiers, names in different languages, and relationships between franchises, providing a comprehensive representation of game franchises as returned by the ScreenScraper API.
    /// </summary>
    public class ssGameFranchise
    {
        /// <summary>
        /// ID of the franchise, serving as a unique identifier for the franchise in the ScreenScraper API. This property allows for structured access to franchise information based on its unique ID, enabling the application to reference and organize franchises effectively based on the data returned by the ScreenScraper API.
        /// </summary>
        public string? id { get; set; }
        /// <summary>
        /// Short name of the franchise, providing a concise identifier for the franchise. This property is used to access a brief name for the franchise, which can be useful for display purposes or when referencing franchises in a more compact form based on the data returned by the ScreenScraper API.
        /// </summary>
        public string? nomcourt { get; set; }
        /// <summary>
        /// Indicates whether this franchise is the main franchise for a game. This property can be used to identify the primary franchise associated with a game, allowing for structured access to franchise information based on its significance or relevance to the game as returned by the ScreenScraper API.
        /// </summary>
        public string? principale { get; set; }
        /// <summary>
        /// ID of the parent franchise, if applicable, indicating a hierarchical relationship between franchises. This property allows for structured access to franchise information based on parent-child relationships, enabling the application to organize franchises effectively based on their relationships as returned by the ScreenScraper API.
        /// </summary>
        public string? parentid { get; set; }
        /// <summary>
        /// List of names for the franchise in different languages, providing localized representations of the franchise name. This property allows for structured access to franchise names based on language, enabling the application to display franchise names appropriately for different locales as returned by the ScreenScraper API.
        /// </summary>
        public List<ssLanguageText>? noms { get; set; }
    }
}