namespace gaseous_server.Models.ScreenScraper
{
    /// <summary>
    /// Standard header class for ScreenScraper API results
    /// </summary>
    public class ssHeader
    {
        public string? APIversion { get; set; }
        public DateTime? dateTime { get; set; }
        public string? commandRequested { get; set; }
        public bool? success { get; set; }
        public string? error { get; set; }
    }
}