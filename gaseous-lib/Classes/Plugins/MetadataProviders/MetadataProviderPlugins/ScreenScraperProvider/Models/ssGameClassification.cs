namespace gaseous_server.Models.ScreenScraper
{
    /// <summary>
    /// Represents a game classification item for the ScreenScraper API, containing the type of classification and the associated text. This class is used to deserialize game classification data from the ScreenScraper API responses, allowing for structured access to different classifications or categories associated with a game. The type property indicates the specific type of classification (e.g., genre, theme, etc.), while the text property contains the information or description relevant to that classification type. This structure enables the application to handle various classifications of games effectively based on the information returned by the ScreenScraper API.
    /// </summary>
    public class ssGameClassification
    {
        /// <summary>
        /// Type of classification for the game, such as genre, theme, or other categories used by the ScreenScraper API to classify games. This property allows for structured access to different classifications associated with a game, enabling the application to organize and present metadata based on these classifications effectively.
        /// </summary>
        public string? type { get; set; }
        /// <summary>
        /// Text associated with the classification type, containing the information or description relevant to that classification.
        /// </summary>
        public string? text { get; set; }
    }
}