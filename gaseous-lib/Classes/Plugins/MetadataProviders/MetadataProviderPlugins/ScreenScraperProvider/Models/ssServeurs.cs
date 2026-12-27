namespace gaseous_server.Models.ScreenScraper
{
    /// <summary>
    /// Provides information about the ScreenScraper API servers
    /// </summary>
    public class ssServeurs
    {
        /// <summary>
        /// CPU usage of server 1 (average of the last 5 minutes)
        /// </summary>
        public string? cpu1 { get; set; }
        /// <summary>
        /// CPU usage of server 2 (average of the last 5 minutes)
        /// </summary>
        public string? cpu2 { get; set; }
        /// <summary>
        /// CPU usage of server 3 (average of the last 5 minutes)
        /// </summary>
        public string? cpu3 { get; set; }
        /// <summary>
        /// CPU usage of server 4 (average of the last 5 minutes)
        /// </summary>
        public string? cpu4 { get; set; }
        /// <summary>
        /// Number of accesses to the API since the last minute
        /// </summary>
        public string? threadsmin { get; set; }
        /// <summary>
        /// Number of scrapers using the api since the last minute
        /// </summary>
        public string? nbscrapeurs { get; set; }
        /// <summary>
        /// Number of accesses to the API in the current day (GMT+1)
        /// </summary>
        public string? apiacces { get; set; }
        /// <summary>
        /// Closed API for anonymous (unregistered or unidentified) (0: open / 1: closed)
        /// </summary>
        public string? closefornomember { get; set; }
        /// <summary>
        /// Closed API for non-participating members (no validated proposal) (0: open / 1: closed)
        /// </summary>
        public string? closeforleecher { get; set; }
        /// <summary>
        /// Maximum number of threads opened for anonymous (unregistered or unidentified) at the same time by the api
        /// </summary>
        public string? maxthreadfornonmember { get; set; }
        /// <summary>
        /// Current number of threads opened by anonymous (unregistered or unidentified) at the same time by the api
        /// </summary>
        public string? threadfornonmember { get; set; }
        /// <summary>
        /// Maximum number of threads open for members at the same time by the api
        /// </summary>
        public string? maxthreadformember { get; set; }
        /// <summary>
        /// Current number of threads opened by members at the same time by the api
        /// </summary>
        public string? threadformember { get; set; }
    }
}