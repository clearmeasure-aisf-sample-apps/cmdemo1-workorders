using System.Threading.RateLimiting;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Options;

namespace ClearMeasure.Bootcamp.UI.Server.RateLimiting;

/// <summary>
/// Enforces sliding-window limits on every path <see cref="PathBasedRateLimitGate"/> covers, with or without
/// <see cref="EnableRateLimitingAttribute"/> on the endpoint.
/// </summary>
public sealed class RateLimitingMiddleware(
    RequestDelegate next,
    IOptionsMonitor<ApiRateLimitingOptions> optionsMonitor,
    PartitionedRateLimiter<HttpContext> limiter)
{
    public const string HeaderLimit = "X-RateLimit-Limit";
    public const string HeaderRemaining = "X-RateLimit-Remaining";
    public const string HeaderReset = "X-RateLimit-Reset";

    public async Task InvokeAsync(HttpContext context)
    {
        var options = optionsMonitor.CurrentValue;
        if (!ApiRateLimitingDecision.AppliesTo(context, options))
        {
            await next(context);
            return;
        }

        using var permit = await limiter.AcquireAsync(context, permitCount: 1, context.RequestAborted);
        if (!permit.IsAcquired)
        {
            await RateLimitResponseWriter.WriteRateLimitedResponseAsync(context, options);
            return;
        }

        RateLimitResponseWriter.AddRateLimitHeaders(context, limiter, options);
        await next(context);
    }
}
