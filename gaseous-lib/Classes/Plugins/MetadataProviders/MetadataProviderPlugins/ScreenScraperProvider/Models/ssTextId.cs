namespace gaseous_server.Models.ScreenScraper
{
    /// <summary>
    /// Represents a text item for the ScreenScraper API, containing an identifier and the associated text. This class is used to deserialize text data from the ScreenScraper API responses, allowing for structured access to various pieces of information based on their identifiers. The id property serves as a unique identifier for the specific piece of information, while the text property contains the actual information or description associated with that identifier. This structure allows for flexible handling of different types of text information returned by the ScreenScraper API,
    /// </summary>
    public class ssTextId
    {
        /// <summary>
        /// Identifier for the text item, which can be used to categorize or reference specific pieces of information returned by the ScreenScraper API. This identifier allows for structured access to different types of text information, enabling the application to handle various metadata fields effectively based on their unique IDs.
        /// </summary>
        public string? id { get; set; }
        /// <summary>
        /// Text associated with the identifier, containing the actual information or description relevant to that identifier.
        /// </summary>
        public string? text { get; set; }
    }
}