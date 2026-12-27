namespace gaseous_server.Models.ScreenScraper
{
    /// <summary>
    /// Provides information about the ScreenScraper API user, including API usage and rate limit information. This class is used to track how many API calls have been made and when the limits will reset to manage API rate limits effectively. 
    /// </summary>
    public class ssUser
    {
        /// <summary>
        /// username of the user on ScreenScraper
        /// </summary>
        public string? id { get; set; }
        /// <summary>
        /// user's digital identifier on ScreenScraper
        /// </summary>
        public string? numid { get; set; }
        /// <summary>
        /// user level on ScreenScraper
        /// </summary>
        public string? niveau { get; set; }
        /// <summary>
        /// level of financial contribution on ScreenScraper (2 = 1 Additional Thread / 3 and + = 5 Additional Threads)
        /// </summary>
        public string? contribution { get; set; }
        /// <summary>
        /// Counter of valid contributions (system media) proposed by the user
        /// </summary>
        public string? uploadsysteme { get; set; }
        /// <summary>
        /// Valid contribution counter (text info) proposed by the user
        /// </summary>
        public string? uploadinfos { get; set; }
        /// <summary>
        /// Valid contributions counter (association of roms) proposed by the user
        /// </summary>
        public string? romasso { get; set; }
        /// <summary>
        /// Counter of valid contributions (game media) proposed by the user
        /// </summary>
        public string? uploadmedia { get; set; }
        /// <summary>
        /// Number of user proposals validated by a moderator
        /// </summary>
        public string? propositionok { get; set; }
        /// <summary>
        /// Number of user proposals rejected by a moderator
        /// </summary>
        public string? propositionko { get; set; }
        /// <summary>
        /// Percentage of refusal of the user's proposal
        /// </summary>
        public string? quotarefu { get; set; }
        /// <summary>
        /// Number of threads allowed for the user (also indicated for non-registered)
        /// </summary>
        public string? maxthreads { get; set; }
        /// <summary>
        /// Download speed (in KB/s) allowed for the user (also indicated for non-registered)
        /// </summary>
        public string? maxdownloadspeed { get; set; }
        /// <summary>
        /// Total number of calls to the api during the day in short GMT+1 (resets at 0:00 GMT+1)
        /// </summary>
        public string? requeststoday { get; set; }
        /// <summary>
        /// Number of calls to the api with negative feedback (rom/game not found) during the day in short GMT+1 (resets at 0:00 GMT+1)
        /// </summary>
        public string? requestskotoday { get; set; }
        /// <summary>
        /// Maximum number of API calls allowed per minute for the user
        /// </summary>
        public string? maxrequestspermin { get; set; }
        /// <summary>
        /// Maximum number of calls to the API allowed per day for the user
        /// </summary>
        public string? maxrequestsperday { get; set; }
        /// <summary>
        /// Number of calls to the api with a negative feedback (rom/game not found) maximum allowed per day for the user
        /// </summary>
        public string? maxrequestskoperday { get; set; }
        /// <summary>
        /// number of user visits to ScreenScraper
        /// </summary>
        public string? visites { get; set; }
        /// <summary>
        /// date of the user's last visit to ScreenScraper (format: yyyy-mm-dd hh:mm:ss)
        /// </summary>
        public string? datedernierevisite { get; set; }
        /// <summary>
        /// favorite region of user visits on ScreenScraper (france,europe,usa,japon)
        /// </summary>
        public string? favregion { get; set; }
    }
}