namespace gaseous_server.Models.ScreenScraper
{
    /// <summary>
    /// Represents a game item for the ScreenScraper API, containing various properties such as ID, ROM ID, names in different regions, and other metadata fields. This class is used to deserialize game data from the ScreenScraper API responses, allowing for structured access to detailed information about games based on their ROM hashes or IDs. The properties include identifiers, names in different regions, developer and publisher information, player counts, ratings, classifications, release dates, genres, modes, franchises, and associated media, providing a comprehensive representation of a game as returned by the ScreenScraper API.
    /// </summary>
    public class ssGame
    {
        /// <summary>
        /// ID of the game, serving as a unique identifier for the game in the ScreenScraper API. This property allows for structured access to game information based on its unique ID, enabling the application to reference and organize games effectively based on the data returned by the ScreenScraper API.
        /// </summary>
        public long? id { get; set; }
        /// <summary>
        /// ROM ID associated with the game, providing a reference to the specific ROM for which the metadata is relevant. This property allows for structured access to game information based on its ROM ID, enabling the application to manage and present metadata effectively based on the ROM information provided by the ScreenScraper API.
        /// </summary>
        public long? romid { get; set; }
        /// <summary>
        /// Indicates whether the item is not a game, which can be used to filter out non-game items from the metadata results. This property allows for structured access to game information based on its classification as a game or non-game item, enabling the application to manage and present metadata effectively based on the type of item returned by the ScreenScraper API.
        /// </summary>
        public bool? notgame { get; set; }
        /// <summary>
        /// List of names for the game in different regions, providing localized information about the game's title based on regional preferences. This property allows for structured access to game names in various regions, enabling the application to present game information effectively based on regional differences in game titles as returned by the ScreenScraper API.
        /// </summary>
        public List<ssRegionalText>? noms { get; set; }
        /// <summary>
        /// Indicates if the game is a clone of another game, which can be used to identify and manage metadata for games that are variations or derivatives of other games. This property allows for structured access to game information based on its classification as a clone, enabling the application to handle and present metadata effectively based on the relationships between games as returned by the ScreenScraper API.
        /// </summary>
        public string? cloneof { get; set; }
        /// <summary>
        /// System associated with the game, providing information about the platform or console for which the game was released. This property allows for structured access to game information based on its associated system, enabling the application to manage and present metadata effectively based on the platform information provided by the ScreenScraper API.
        /// </summary>
        public ssTextId? systeme { get; set; }
        /// <summary>
        /// Publisher of the game, providing information about the company or entity responsible for publishing the game. This property allows for structured access to game information based on its publisher, enabling the application to manage and present metadata effectively based on the publisher information provided by the ScreenScraper API.
        /// </summary>
        public ssTextId? editeur { get; set; }
        /// <summary>
        /// Developer of the game, providing information about the company or entity responsible for developing the game. This property allows for structured access to game information based on its developer, enabling the application to manage and present metadata effectively based on the developer information provided by the ScreenScraper API.
        /// </summary>
        public ssTextId? developpeur { get; set; }
        /// <summary>
        /// Number of players supported by the game, providing information about the multiplayer capabilities of the game. This property allows for structured access to game information based on its player count, enabling the application to manage and present metadata effectively based on the multiplayer information provided by the ScreenScraper API.
        /// </summary>
        public KeyValuePair<string, string>? joueurs { get; set; }
        /// <summary>
        /// Rating of the game, providing information about the game's quality or popularity based on user ratings or reviews. This property allows for structured access to game information based on its rating, enabling the application to manage and present metadata effectively based on the rating information provided by the ScreenScraper API.
        /// </summary>
        public KeyValuePair<string, string>? note { get; set; }
        /// <summary>
        /// Top staff associated with the game, providing information about key personnel involved in the game's development or production. This property allows for structured access to game information based on its top staff, enabling the application to manage and present metadata effectively based on the personnel information provided by the ScreenScraper API.
        /// </summary>
        public string? topstaff { get; set; }
        /// <summary>
        /// Rotation of the game, providing information about the orientation or display settings for the game. This property allows for structured access to game information based on its rotation, enabling the application to manage and present metadata effectively based on the display information provided by the ScreenScraper API.
        /// </summary>
        public string? rotation { get; set; }
        /// <summary>
        /// Synopsis of the game, providing a brief description or summary of the game's plot, gameplay, or features. This property allows for structured access to game information based on its synopsis, enabling the application to manage and present metadata effectively based on the descriptive information provided by the ScreenScraper API.
        /// </summary>
        public List<ssLanguageText>? synopsis { get; set; }
        /// <summary>
        /// List of classifications associated with the game, providing information about the various categories or classifications that apply to the game. This property allows for structured access to game information based on its classifications, enabling the application to manage and present metadata effectively based on the classification information provided by the ScreenScraper API.
        /// </summary>
        public List<ssGameClassification>? classifications { get; set; }
        /// <summary>
        /// List of release dates for the game in different regions, providing information about when the game was released in various regions. This property allows for structured access to game information based on its release dates, enabling the application to manage and present metadata effectively based on regional differences in game release dates as returned by the ScreenScraper API.
        /// </summary>
        public List<ssGameDate>? dates { get; set; }
        /// <summary>
        /// List of genres associated with the game, providing information about the various genres that apply to the game. This property allows for structured access to game information based on its genres, enabling the application to manage and present metadata effectively based on the genre information provided by the ScreenScraper API.
        /// </summary>
        public List<ssGameGenre>? genres { get; set; }
        /// <summary>
        /// List of game modes associated with the game, providing information about the various modes of play that apply to the game. This property allows for structured access to game information based on its game modes, enabling the application to manage and present metadata effectively based on the game mode information provided by the ScreenScraper API.
        /// </summary>
        public List<ssGameMode>? modes { get; set; }
        /// <summary>
        /// List of franchises associated with the game, providing information about the various franchises that apply to the game. This property allows for structured access to game information based on its franchises, enabling the application to manage and present metadata effectively based on the franchise information provided by the ScreenScraper API.
        /// </summary>
        public List<ssGameFranchise>? familles { get; set; }
        /// <summary>
        /// List of media associated with the game, providing information about the various media types that apply to the game. This property allows for structured access to game information based on its media, enabling the application to manage and present metadata effectively based on the media information provided by the ScreenScraper API.
        /// </summary>
        public List<ssMedia>? medias { get; set; }
        /// <summary>
        /// List of ROMs associated with the game, providing information about the various ROM files that apply to the game. This property allows for structured access to game information based on its ROMs, enabling the application to manage and present metadata effectively based on the ROM information provided by the ScreenScraper API.
        /// </summary>
        public List<ssRom>? roms { get; set; }
    }
}