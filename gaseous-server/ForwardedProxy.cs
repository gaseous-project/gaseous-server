using System.Net;
using gaseous_server.Classes;
using gaseous_server.Classes.Configuration.Models.Security;
using Microsoft.AspNetCore.HttpOverrides;

namespace gaseous_server;

public static class ForwardedProxy
{
    public static void Configure(ForwardedHeadersOptions options, ReverseProxy configuration)
    {
        options.RequireHeaderSymmetry = configuration.RequireHeaderSymmetry;
        options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;

        foreach (var proxy in configuration.KnownProxies ?? new List<string>())
        {
            if (IPAddress.TryParse(proxy, out var address))
                options.KnownProxies.Add(address);
            else if (!string.IsNullOrWhiteSpace(proxy))
                Logging.LogKey(Logging.LogType.Warning, Logging.LogMessage.forwardedheaders_invalid_knownproxy_ip, new[] { proxy });
        }

        foreach (var network in configuration.KnownNetworks ?? new List<string>())
        {
            try
            {
                if (string.IsNullOrWhiteSpace(network)) continue;
                var parts = network.Split('/', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
                if (parts.Length != 2)
                {
                    Logging.LogKey(Logging.LogType.Warning, Logging.LogMessage.forwardedheaders_invalid_knownnetwork, new[] { network });
                    continue;
                }
                if (!IPAddress.TryParse(parts[0], out var prefix))
                {
                    Logging.LogKey(Logging.LogType.Warning, Logging.LogMessage.forwardedheaders_invalid_knownnetwork_address, new[] { parts[0] });
                    continue;
                }
                if (!int.TryParse(parts[1], out var prefixLength))
                {
                    Logging.LogKey(Logging.LogType.Warning, Logging.LogMessage.forwardedheaders_invalid_knownnetwork_prefixlen, new[] { parts[1] });
                    continue;
                }
                options.KnownNetworks.Add(new Microsoft.AspNetCore.HttpOverrides.IPNetwork(prefix, prefixLength));
            }
            catch (ArgumentException ex)
            {
                Logging.LogKey(Logging.LogType.Warning, Logging.LogMessage.forwardedheaders_failed_add_knownnetwork, new[] { network }, ex);
            }
        }
    }
}
