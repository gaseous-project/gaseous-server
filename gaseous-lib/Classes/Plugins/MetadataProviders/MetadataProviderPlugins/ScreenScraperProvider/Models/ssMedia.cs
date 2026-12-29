using gaseous_server.Classes;

namespace gaseous_server.Models.ScreenScraper
{
    /// <summary>
    /// Represents a media item for the ScreenScraper API, containing properties such as type, URL, region, and various hash values. This class is used to deserialize media data from the ScreenScraper API responses, allowing for structured access to media information. The properties include the type of media (e.g., screenshot, box art), the URL where the media can be accessed, the region associated with the media, and various hash values (CRC, MD5, SHA1) for verifying the integrity of the media file. This structure provides a comprehensive representation of media as returned by the ScreenScraper API.
    /// </summary>
    public class ssMedia
    {
        public static string Endpoint(string SoftName, string DevClientId, string DevSecret, string ClientId, string ClientSecret, long jeuid, long systemid, string media, string? type)
        {
            string endpointName = "";
            switch (type)
            {
                case "video":
                case "video-normalized":
                    endpointName = "mediaVideoJeu";
                    break;
                case "manuel":
                    endpointName = "mediaManuelJeu";
                    break;
                case "pictoliste":
                    endpointName = "mediaGroup";
                    break;
                case "pictomonochrome":
                case "pictocouleur":
                    endpointName = "mediaCompagnie";
                    break;
                default:
                    endpointName = "mediaJeu";
                    break;
            }

            string mediaParam = media;
            if (!String.IsNullOrEmpty(type))
            {
                mediaParam = $"{media}({type})";
            }

            return $"https://api.screenscraper.fr/api2/{endpointName}.php?devid={DevClientId}&devpassword={DevSecret}&softname={SoftName}&ssid={ClientId}&sspassword={ClientSecret}&systemeid={systemid}&jeuid={jeuid}&media={mediaParam}";
        }

        /// <summary>
        /// Type of media, such as "screenshot", "boxart", "banner", etc., indicating the category or purpose of the media item. This property allows for structured access to media information based on its type, enabling the application to organize and present media effectively based on the type of media returned by the ScreenScraper API.
        /// </summary>
        public string? type { get; set; }
        /// <summary>
        /// URL where the media can be accessed, providing a direct link to the media file associated with the game. This property allows for structured access to media information based on its URL, enabling the application to retrieve and display media effectively based on the URL provided by the ScreenScraper API.
        /// </summary>
        public string? parent { get; set; }
        /// <summary>
        /// URL where the media can be accessed, providing a direct link to the media file associated with the game. This property allows for structured access to media information based on its URL, enabling the application to retrieve and display media effectively based on the URL provided by the ScreenScraper API.
        /// </summary>
        public string? url { get; set; }
        /// <summary>
        /// Original URL of the media file, providing a reference to the source location of the media. This property allows for structured access to media information based on its original URL, enabling the application to track and manage media effectively based on the source location provided by the ScreenScraper API.
        /// </summary>
        public string? originalUrl { get; set; }
        /// <summary>
        /// Region associated with the media, such as France, Europe, USA, or Japan. This property is used to identify the specific region for which the media information is relevant, allowing for localized metadata retrieval based on regional differences in game releases or information as returned by the ScreenScraper API.
        /// </summary>
        public string? region { get; set; }
        /// <summary>
        /// Indicates whether the media is the main media for the game (0 = no / 1 = yes). This property can be used to identify the primary media associated with a game, allowing for structured access to media information based on its significance or relevance to the game as returned by the ScreenScraper API.
        /// </summary>
        public string? support { get; set; }
        /// <summary>
        /// CRC hash value for the media file, used for verifying the integrity of the media file. This property allows for structured access to media information based on its CRC hash, enabling the application to validate the media file effectively based on the hash value provided by the ScreenScraper API.
        /// </summary>
        public string? crc { get; set; }
        /// <summary>
        /// MD5 hash value for the media file, used for verifying the integrity of the media file. This property allows for structured access to media information based on its MD5 hash, enabling the application to validate the media file effectively based on the hash value provided by the ScreenScraper API.
        /// </summary>
        public string? md5 { get; set; }
        /// <summary>
        /// SHA1 hash value for the media file, used for verifying the integrity of the media file. This property allows for structured access to media information based on its SHA1 hash, enabling the application to validate the media file effectively based on the hash value provided by the ScreenScraper API.
        /// </summary>
        public string? sha1 { get; set; }
        /// <summary>
        /// Size of the media file, providing information about the file's storage requirements. This property allows for structured access to media information based on its size, enabling the application to manage storage and display media effectively based on the size information provided by the ScreenScraper API.
        /// </summary>
        public string? size { get; set; }
        /// <summary>
        /// Format of the media file, indicating the file type or encoding used. This property allows for structured access to media information based on its format, enabling the application to handle and display media effectively based on the format information provided by the ScreenScraper API.
        /// </summary>
        public string? format { get; set; }
    }
}