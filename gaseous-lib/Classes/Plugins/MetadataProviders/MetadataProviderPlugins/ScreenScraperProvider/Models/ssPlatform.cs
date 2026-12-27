namespace gaseous_server.Models.ScreenScraper
{
    /// <summary>
    /// Represents a platform item for the ScreenScraper API, containing properties such as ID, parent ID, and names in different languages. This class is used to deserialize platform data from the ScreenScraper API responses, allowing for structured access to platform information associated with games. The properties include identifiers, parent-child relationships between platforms, and names in different languages, providing a comprehensive representation of platforms as returned by the ScreenScraper API.
    /// </summary>
    public class ssPlatform
    {
        /// <summary>
        /// digital identifier of the system (to be provided again in other API requests)
        /// </summary>
        public long? id { get; set; }
        /// <summary>
        /// digital identifier of the parent system
        /// </summary>
        public long? parentid { get; set; }
        ///<summary>
        /// List of names for the platform in different languages, providing localized information about the platform based on language preferences. This property allows for structured access to platform names in various languages, enabling the application to present platform information effectively based on the language preferences of users or regional differences in platform information as returned by the ScreenScraper API.
        /// </summary>
        public Dictionary<string, string> noms { get; set; }
        /// <summary>
        /// extensions of usable rom files (all emulators combined)
        /// </summary>
        public string? extensions { get; set; }
        /// <summary>
        /// Name of the system production company
        /// </summary>
        public string? compagnie { get; set; }
        /// <summary>
        /// System type (Arcade,Console,Portable Console,Arcade Emulation,Fipper,Online,Computer,Smartphone)
        /// </summary>
        public string? type { get; set; }
        /// <summary>
        /// Year of production start
        /// </summary>
        public string? datedebut { get; set; }
        /// <summary>
        /// Year of end of production
        /// </summary>
        public string? datefin { get; set; }
        /// <summary>
        /// Type(s) of roms
        /// </summary>
        public string? romtype { get; set; }
        /// <summary>
        /// Type of the original system media
        /// </summary>
        public string? romTypesListe { get; set; }
        /// <summary>
        /// List of media associated with the platform
        /// </summary>
        public List<ssMedia>? medias { get; set; }
    }
}