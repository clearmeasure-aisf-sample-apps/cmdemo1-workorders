namespace ClearMeasure.Bootcamp.UI.Server.RateLimiting;

/// <summary>
/// The single answer to "does API rate limiting apply to this request?", consulted by
/// <see cref="RateLimitingMiddleware"/> and by the partition factory registered in
/// <see cref="ApiRateLimitingExtensions.AddApiRateLimiting"/>. Each term is a named predicate; the path term is
/// <see cref="PathBasedRateLimitGate"/>, so endpoint metadata never switches limiting off (#2071).
/// </summary>
internal static class ApiRateLimitingDecision
{
    /// <summary>The full decision: limiting is enabled and the path is rate limited.</summary>
    internal static bool AppliesTo(HttpContext context, ApiRateLimitingOptions options) =>
        IsEnabled(options) && IsRateLimitedPath(context);

    /// <summary>
    /// Enabled term: <see cref="ApiRateLimitingOptions.Enabled"/>.
    /// </summary>
    internal static bool IsEnabled(ApiRateLimitingOptions options) => options.Enabled;

    /// <summary>
    /// Path term: <see cref="PathBasedRateLimitGate"/> covers the request path.
    /// </summary>
    internal static bool IsRateLimitedPath(HttpContext context) => PathBasedRateLimitGate.AppliesTo(context);
}
