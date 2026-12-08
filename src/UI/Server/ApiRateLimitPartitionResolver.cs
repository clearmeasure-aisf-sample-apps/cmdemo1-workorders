using ClearMeasure.Bootcamp.UI.Shared;

namespace ClearMeasure.Bootcamp.UI.Server;

internal static class ApiRateLimitPartitionResolver
{
    internal static string Resolve(HttpContext httpContext, string apiKeyHeaderName)
    {
        if (TryGetKeyPartition(httpContext, apiKeyHeaderName, out var keyPartition))
        {
            return keyPartition;
        }

        if (TryGetUserPartition(httpContext, out var userPartition))
        {
            return userPartition;
        }

        if (TryGetSignedInUserPartition(httpContext, out var signedInPartition))
        {
            return signedInPartition;
        }

        return TryGetIpPartition(httpContext, out var ipPartition) ? ipPartition : "anonymous";
    }

    private static bool TryGetKeyPartition(HttpContext httpContext, string apiKeyHeaderName, out string partition)
    {
        partition = string.Empty;
        if (string.IsNullOrWhiteSpace(apiKeyHeaderName)
            || !httpContext.Request.Headers.TryGetValue(apiKeyHeaderName, out var keyValues))
        {
            return false;
        }

        var key = keyValues.ToString();
        if (string.IsNullOrWhiteSpace(key))
        {
            return false;
        }

        partition = "key:" + key;
        return true;
    }

    private static bool TryGetUserPartition(HttpContext httpContext, out string partition)
    {
        partition = string.Empty;
        var userName = httpContext.User.Identity?.Name;
        if (string.IsNullOrEmpty(userName))
        {
            return false;
        }

        partition = "user:" + userName;
        return true;
    }

    /// <summary>
    /// The browser client names its signed-in user in the <see cref="FeatureFlagUserHeader"/> on every single-API post, and
    /// the picker sign-in has no server identity. Counting each such user apart keeps a team that shares one address (an
    /// office, a test runner) from spending one 100-a-minute allowance between them; the address stays in the key so the
    /// same name from two addresses is two callers. The header is as trusted here as it is for feature flags.
    /// </summary>
    private static bool TryGetSignedInUserPartition(HttpContext httpContext, out string partition)
    {
        partition = string.Empty;
        var userName = FeatureFlagUserHeader.Decode(httpContext.Request.Headers[FeatureFlagUserHeader.Name].ToString());
        if (userName is null)
        {
            return false;
        }

        partition = $"ip:{httpContext.Connection.RemoteIpAddress}|signed-in:{userName}";
        return true;
    }

    private static bool TryGetIpPartition(HttpContext httpContext, out string partition)
    {
        partition = string.Empty;
        var remoteIp = httpContext.Connection.RemoteIpAddress?.ToString();
        if (string.IsNullOrEmpty(remoteIp))
        {
            return false;
        }

        partition = "ip:" + remoteIp;
        return true;
    }
}
