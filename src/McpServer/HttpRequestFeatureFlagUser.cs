using ClearMeasure.Bootcamp.Core.FeatureFlags;
using ClearMeasure.Bootcamp.UI.Shared;

namespace ClearMeasure.Bootcamp.McpServer;

/// <summary>
/// Reads the user of the current HTTP request from <see cref="FeatureFlagUserHeader.Name"/>. Outside a request
/// (background services, workers) there is no user and flags evaluate without targeting.
/// </summary>
public sealed class HttpRequestFeatureFlagUser(IHttpContextAccessor httpContextAccessor) : IFeatureFlagUserAccessor
{
    /// <inheritdoc />
    public string? UserName =>
        FeatureFlagUserHeader.Decode(httpContextAccessor.HttpContext?.Request.Headers[FeatureFlagUserHeader.Name].FirstOrDefault());
}
