namespace gaseous_server.Models.ScreenScraper
{
    /// <summary>
    /// Represents a game genre item for the ScreenScraper API, containing properties such as ID, name, and parent-child relationships between genres. This class is used to deserialize game genre data from the ScreenScraper API responses, allowing for structured access to genre information associated with games. The properties include identifiers, names in different languages, and relationships between genres, providing a comprehensive representation of game genres as returned by the ScreenScraper API.
    /// </summary>
    public class ssGameGenre
    {
        /// <summary>
        /// ID of the genre, serving as a unique identifier for the genre in the ScreenScraper API. This property allows for structured access to genre information based on its unique ID, enabling the application to reference and organize genres effectively based on the data returned by the ScreenScraper API.
        /// </summary>
        public string? id { get; set; }
        /// <summary>
        /// Short name of the genre, providing a concise identifier for the genre. This property is used to access a brief name for the genre, which can be useful for display purposes or when referencing genres in a more compact form based on the data returned by the ScreenScraper API.
        /// </summary>
        public string? nomcourt { get; set; }
        /// <summary>
        /// Indicates whether this genre is the main genre for a game. This property can be used to identify the primary genre associated with a game, allowing for structured access to genre information based on its significance or relevance to the game as returned by the ScreenScraper API.
        /// </summary>
        public string? principale { get; set; }
        /// <summary>
        /// ID of the parent genre, if applicable, indicating a hierarchical relationship between genres. This property allows for structured access to genre information based on parent-child relationships, enabling the application to organize genres effectively based on their relationships as returned by the ScreenScraper API.
        /// </summary>
        public string? parentid { get; set; }
        /// <summary>
        /// List of names for the genre in different languages, providing localized information about the genre based on language preferences. This property allows for structured access to genre names in various languages, enabling the application to present genre information effectively based on the language preferences of users or regional differences in game information as returned by the ScreenScraper API.
        /// </summary>
        public List<ssLanguageText>? noms { get; set; }
    }
}