using System.Net;
using Microsoft.AspNetCore.HttpOverrides;
using IPNetwork = System.Net.IPNetwork;

namespace Sehatak.Api.Filters;

/// <summary>
/// Behind a proxy, such as Nginx or Cloudflare, every connection comes from the proxy, so the request limits would
/// count all the visitors as one. ReverseProxy:TrustedAddresses lists the proxies, as addresses or ranges
/// ("127.0.0.1", "173.245.48.0/20"), and the visitor's address is then read from what they forward.
/// Anyone else who sends that header is ignored.
/// </summary>
public static class ReverseProxy
{
    public static void UseTrustedProxies(this WebApplication app)
    {
        var addresses = app.Configuration.GetSection("ReverseProxy:TrustedAddresses").Get<string[]>() ?? [];
        if (addresses.Length == 0)
        {
            if (app.Environment.IsProduction())
                app.Logger.LogWarning("ReverseProxy:TrustedAddresses is empty. Fill it in if a proxy is in front of this API, or all the visitors share the same request limits.");
            return;
        }

        var options = new ForwardedHeadersOptions
        {
            ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto,
            // There may be more than one proxy. It stops at the first address that isn't in the list.
            ForwardLimit = null
        };
        options.KnownProxies.Clear();
        options.KnownIPNetworks.Clear();
        foreach (var address in addresses)
        {
            if (address.Contains('/')) options.KnownIPNetworks.Add(IPNetwork.Parse(address));
            else options.KnownProxies.Add(IPAddress.Parse(address));
        }
        app.UseForwardedHeaders(options);
    }
}
