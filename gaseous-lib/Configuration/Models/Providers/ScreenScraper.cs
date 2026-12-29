using Newtonsoft.Json;

namespace gaseous_server.Classes.Configuration.Models.Providers
{
    public class ScreenScraper
    {
        private static string _DefaultDevClientID
        {
            get
            {
                if (!String.IsNullOrEmpty(Environment.GetEnvironmentVariable("screenscraperdevclientid")))
                {
                    return Environment.GetEnvironmentVariable("screenscraperdevclientid");
                }
                else
                {
                    return "";
                }
            }
        }

        private static string _DefaultDevSecret
        {
            get
            {
                if (!String.IsNullOrEmpty(Environment.GetEnvironmentVariable("screenscraperdevsecret")))
                {
                    return Environment.GetEnvironmentVariable("screenscraperdevsecret");
                }
                else
                {
                    return "";
                }
            }
        }

        private static string _DefaultClientID
        {
            get
            {
                if (!String.IsNullOrEmpty(Environment.GetEnvironmentVariable("screenscraperclientid")))
                {
                    return Environment.GetEnvironmentVariable("screenscraperclientid");
                }
                else
                {
                    return "";
                }
            }
        }

        private static string _DefaultSecret
        {
            get
            {
                if (!String.IsNullOrEmpty(Environment.GetEnvironmentVariable("screenscrapersecret")))
                {
                    return Environment.GetEnvironmentVariable("screenscrapersecret");
                }
                else
                {
                    return "";
                }
            }
        }

        private static bool _MetadataUseHasheousProxy
        {
            get
            {
                if (!String.IsNullOrEmpty(Environment.GetEnvironmentVariable("screenscraperusehasheousproxy")))
                {
                    return bool.Parse(Environment.GetEnvironmentVariable("screenscraperusehasheousproxy"));
                }
                else
                {
                    return false;
                }
            }
        }

        public string DevClientId = _DefaultDevClientID;
        public string DevSecret = _DefaultDevSecret;
        public string ClientId = _DefaultClientID;
        public string Secret = _DefaultSecret;
        public bool UseHasheousProxy = _MetadataUseHasheousProxy;
    }
}