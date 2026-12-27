namespace gaseous_server.Models.ScreenScraper
{
    /// <summary>
    /// Represents a regional text item for the ScreenScraper API, containing information about the region and the associated text. This class is used to deserialize regional text data from the ScreenScraper API responses, allowing for structured access to localized information based on different regions. The region property indicates the specific region (e.g., France, Europe, USA, Japan) associated with the text, while the text property contains the localized information relevant to that region.
    /// </summary>
    public class ssRegionalText
    {
        /// <summary>
        /// Region associated with the text, such as France, Europe, USA, or Japan. This property is used to identify the specific region for which the text information is relevant, allowing for localized metadata retrieval based on regional preferences and differences in game releases or information.
        /// </summary>
        public string? region { get; set; }
        /// <summary>
        /// Text associated with the region, containing localized information relevant to that region.
        /// </summary>
        public string? text { get; set; }
    }
}