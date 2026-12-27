namespace gaseous_server.Models.ScreenScraper
{
    /// <summary>
    /// Represents a language-specific text item for the ScreenScraper API, containing the language code and the associated text. This class is used to deserialize language-specific text data from the ScreenScraper API responses, allowing for structured access to localized information based on different languages. The langue property indicates the specific language (e.g., "en" for English, "fr" for French) associated with the text, while the text property contains the localized information relevant to that language. This structure enables the application to handle multilingual metadata effectively based on the language preferences of users or regional differences in game information.
    /// </summary>
    public class ssLanguageText
    {
        /// <summary>
        /// Language code associated with the text, such as "en" for English or "fr" for French. This property is used to identify the specific language for which the text information is relevant, allowing for localized metadata retrieval based on language preferences and differences in game releases or information across different languages.
        /// </summary>
        public string? langue { get; set; }
        /// <summary>
        /// Text associated with the language code, containing the localized information relevant to that language.
        /// </summary>
        public string? text { get; set; }
    }
}