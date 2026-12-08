using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.HttpOverrides;

namespace ClearMeasure.Bootcamp.UI.Server;

/// <summary>
/// Makes the connection's remote address the caller's address when the app runs behind the platform's ingress proxy.
/// Without it every caller reaches the app from the proxy's address, so the rate limiter (which falls back to the remote
/// address for a caller with no API key or signed-in user) counts all callers of a replica together, and a few busy
/// users or a test run get everyone's pages refused with 429.
/// </summary>
/// <remarks>
/// Only <c>X-Forwarded-For</c> is read, and only its last entry, the one the ingress proxy itself appended, so a caller
/// cannot choose its own partition by sending the header. The scheme and host are left as the app sees them.
/// </remarks>
public static class ForwardedClientAddress
{
    public static ForwardedHeadersOptions Options()
    {
        var options = new ForwardedHeadersOptions
        {
            ForwardedHeaders = ForwardedHeaders.XForwardedFor,
            ForwardLimit = 1
        };
        // The ingress proxy's address is not known ahead of time and only the proxy can reach the app.
        options.KnownIPNetworks.Clear();
        options.KnownProxies.Clear();
        return options;
    }

    public static void Use(WebApplication app) => app.UseForwardedHeaders(Options());
}
