using Microsoft.Extensions.Options;

namespace ClearMeasure.Bootcamp.UI.Server;

/// <summary>
/// Requires authentication for <c>GET /api/health/detailed</c> (and its versioned route), which runs every registered
/// health check, while the liveness probes (<c>/api/health</c>, <c>/_healthcheck</c>) stay public. With the
/// <c>X-Api-Key</c> scheme configured a matching key is required; with it off only an authenticated caller, or any caller
/// in Development, is let through. Everyone else gets 401 before a single health check runs.
/// </summary>
internal static class DetailedHealthAuthGuard
{
    private const string DetailedHealthLeaf = "health/detailed";

    /// <summary>True when the path is the detailed health endpoint, versioned or not, compared case-insensitively.</summary>
    /// <param name="pathValue">The raw request path value.</param>
    public static bool IsDetailedHealthPath(string? pathValue) =>
        string.Equals(ApiPath.Parse(pathValue).Leaf, DetailedHealthLeaf, StringComparison.OrdinalIgnoreCase);

    /// <summary>True when the request may read detailed health: a matching <c>X-Api-Key</c> while the scheme is configured, otherwise an authenticated caller or Development.</summary>
    public static bool IsAllowed(HttpContext context, ApiKeyAuthenticationOptions options, IHostEnvironment environment) =>
        options.IsConfigured
            ? ApiKeyHeaderAuthorization.IsAuthorized(context.Request, options.RequiredValidationKey)
            : IsAllowedWithoutApiKey(context, environment);

    /// <summary>Short-circuits a detailed health request that <see cref="IsAllowed"/> refuses with 401; every other request goes to <paramref name="next"/>.</summary>
    public static async Task InvokeAsync(HttpContext context, RequestDelegate next, ApiKeyAuthenticationOptions options, IHostEnvironment environment)
    {
        if (IsDetailedHealthPath(context.Request.Path.Value) && !IsAllowed(context, options, environment))
        {
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            return;
        }

        await next(context);
    }

    private static bool IsAllowedWithoutApiKey(HttpContext context, IHostEnvironment environment) =>
        IsAuthenticated(context) || environment.IsDevelopment();

    private static bool IsAuthenticated(HttpContext context) =>
        context.User.Identities.Any(identity => identity.IsAuthenticated);
}

/// <summary>Runs <see cref="DetailedHealthAuthGuard"/> in the API guard part of the pipeline.</summary>
public sealed class DetailedHealthAuthMiddleware(RequestDelegate next)
{
    public Task InvokeAsync(
        HttpContext context,
        IOptions<ApiKeyAuthenticationOptions> optionsAccessor,
        IWebHostEnvironment environment) =>
        DetailedHealthAuthGuard.InvokeAsync(context, next, optionsAccessor.Value, environment);
}
