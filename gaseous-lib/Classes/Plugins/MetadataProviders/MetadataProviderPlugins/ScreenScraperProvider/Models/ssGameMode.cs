namespace gaseous_server.Models.ScreenScraper
{
    /// <summary>
    /// Represents a game mode item for the ScreenScraper API, containing properties such as ID, name, and parent-child relationships between game modes. This class is used to deserialize game mode data from the ScreenScraper API responses, allowing for structured access to game mode information associated with games. The properties include identifiers, names in different languages, and relationships between game modes, providing a comprehensive representation of game modes as returned by the ScreenScraper API.
    /// </summary>
    public class ssGameMode
    {
        /// <summary>
        /// ID of the game mode, serving as a unique identifier for the game mode in the ScreenScraper API. This property allows for structured access to game mode information based on its unique ID, enabling the application to reference and organize game modes effectively based on the data returned by the ScreenScraper API.
        /// </summary>
        public string? id { get; set; }
        /// <summary>
        /// Short name of the game mode, providing a concise identifier for the game mode. This property is used to access a brief name for the game mode, which can be useful for display purposes or when referencing game modes in a more compact form based on the data returned by the ScreenScraper API.
        /// </summary>
        public string? nomcourt { get; set; }
        /// <summary>
        /// Indicates whether this game mode is the main mode for a game. This property can be used to identify the primary game mode associated with a game, allowing for structured access to game mode information based on its significance or relevance to the game as returned by the ScreenScraper API.
        /// </summary>
        public string? principale { get; set; }
        /// <summary>
        /// ID of the parent game mode, if applicable, indicating a hierarchical relationship between game modes. This property allows for structured access to game mode information based on parent-child relationships, enabling the application to organize game modes effectively based on their relationships as returned by the ScreenScraper API.
        /// </summary>
        public string? parentid { get; set; }
        /// <summary>
        /// List of names for the game mode in different languages, providing localized information about the game mode based on language preferences. This property allows for structured access to game mode names in various languages, enabling the application to present game mode information effectively based on the language preferences of users or regional differences in game information as returned by the ScreenScraper API.
        /// </summary>
        public List<ssLanguageText>? noms { get; set; }
    }
}