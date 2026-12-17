using Newtonsoft.Json;

namespace gaseous_server.Classes.Configuration.Models.Security
{
    public class ReverseProxy
    {
        // If you have an upstream reverse proxy (nginx/traefik/caddy), add its IPs here.
        // Example: [ "127.0.0.1", "10.0.0.2" ]
        public List<string> KnownProxies { get; set; } = new List<string>();

        // Known networks in CIDR notation.
        // Example: [ "10.0.0.0/8", "192.168.0.0/16" ]
        public List<string> KnownNetworks { get; set; } = new List<string>();

        // Aligns with ForwardedHeadersOptions.RequireHeaderSymmetry.
        // Defaults to true: forwarded headers are only honoured when every
        // address in the chain is itself trusted, so a misconfigured proxy
        // cannot rewrite the client IP with untrusted entries.
        public bool RequireHeaderSymmetry { get; set; } = true;
    }
}