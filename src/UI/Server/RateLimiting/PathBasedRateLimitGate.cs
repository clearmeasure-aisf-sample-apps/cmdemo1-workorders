namespace ClearMeasure.Bootcamp.UI.Server.RateLimiting;

/// <summary>
/// Decides from the request path alone whether the API rate limiter covers a request: the <c>/api</c> tree and the
/// Blazor single-API routes (<see cref="ApiRoutePolicy.IsRateLimitedPath"/>) plus the embedded MCP endpoint at
/// <c>/mcp</c>. Endpoint metadata such as <c>[EnableRateLimiting]</c> is not consulted, so a route that forgets the
/// attribute (the single-API bus, the MCP endpoint) is still limited (#2071).
/// </summary>
internal static class PathBasedRateLimitGate
{
    private static readonly PathString McpPath = new("/mcp");

    /// <summary>True when the request's path is one the rate limiter covers.</summary>
    /// <param name="context">The current request.</param>
    internal static bool AppliesTo(HttpContext context) => IsLimitedPath(context.Request.Path);

    /// <summary>True for the API tree, the single-API routes and <c>/mcp</c>; false for static files and the Blazor fallback.</summary>
    /// <param name="path">The request path.</param>
    internal static bool IsLimitedPath(PathString path) => ApiRoutePolicy.IsRateLimitedPath(path) || IsMcpPath(path);

    /// <summary>True for <c>/mcp</c> and anything beneath it, compared case-insensitively.</summary>
    /// <param name="path">The request path.</param>
    internal static bool IsMcpPath(PathString path) => RequestPathPrefix.IsUnder(path, McpPath);
}
