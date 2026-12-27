namespace gaseous_server.Models.ScreenScraper
{
    public class ssRom
    {
        /// <summary>
        /// numeric identifier of the rom
        /// </summary>
        public long? Id { get; set; }
        /// <summary>
        /// support number (ex: 1 = floppy disk 01 or CD 01)
        /// </summary>
        public int? Romnumsupport { get; set; }
        /// <summary>
        /// total number of supports (ex: 2 = 2 floppy disks or 2 CDs)
        /// </summary>
        public int? romtotalsupport { get; set; }
        /// <summary>
        /// name of the rom file or folder
        /// </summary>
        public string? romfilename { get; set; }
        /// <summary>
        /// octect size of the rom file or size of the contents of the folder
        /// </summary>
        public int? romsize { get; set; }
        /// <summary>
        /// result of the CRC32 calculation of the rom file or the largest file of the "rom" folder
        /// </summary>
        public string? romcrc { get; set; }
        /// <summary>
        /// result of the MD5 calculation of the rom file or the largest file of the "rom" folder
        /// </summary>
        public string? rommd5 { get; set; }
        /// <summary>
        /// result of the SHA1 calculation of the rom file or the largest file of the "rom" folder
        /// </summary>
        public string? romsha1 { get; set; }
        /// <summary>
        /// digital identifier of the parent rom if the rom is a clone (Arcade Systems)
        /// </summary>
        public long? romcloneof { get; set; }
        /// <summary>
        /// Beta version of the game (0 = no / 1 = yes)
        /// </summary>
        public int? Beta { get; set; }
        /// <summary>
        /// Demo version of the game (0 = no / 1 = yes)
        /// </summary>
        public int? Demo { get; set; }
        /// <summary>
        /// Translated version of the game (0 = no / 1 = yes)
        /// </summary>
        public int? trad { get; set; }
        /// <summary>
        /// Modified version of the game (0 = no / 1 = yes)
        /// </summary>
        public int? hack { get; set; }
        /// <summary>
        /// Game not "Official" (0 = no / 1 = yes)
        /// </summary>
        public int? Unl { get; set; }
        /// <summary>
        /// Alternative version of the game (0 = no / 1 = yes)
        /// </summary>
        public int? alt { get; set; } = 0;
        /// <summary>
        /// Best version of the game (0 = no / 1 = yes)
        /// </summary>
        public int? best { get; set; }
        /// <summary>
        /// Compatible Retro Achievement (0 = no / 1 = yes)
        /// </summary>
        public int? Retroachievement { get; set; }
        /// <summary>
        /// Gamelink compatible (0 = no / 1 = yes)
        /// </summary>
        public int? Gamelink { get; set; }
        /// <summary>
        /// Total number of times scraped
        /// </summary>
        public int? nbscrap { get; set; }
        /// <summary>
        /// List of supported languages
        /// </summary>
        public Dictionary<string, List<string>>? langues { get; set; }
        /// <summary>
        /// List of supported regions
        /// </summary>
        public Dictionary<string, List<string>>? regions { get; set; }
    }
}