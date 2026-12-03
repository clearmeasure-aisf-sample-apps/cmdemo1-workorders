using ClearMeasure.Bootcamp.Core.FeatureFlags;

namespace ClearMeasure.Bootcamp.UI.Server.Chaos;

/// <summary>
/// Injects chaos faults (latency, error, db) when the <c>chaos-fault-injection</c> feature flag is enabled and the
/// request carries the <c>X-Chaos-Fault</c> header. Never applies to <c>/_healthcheck</c> so the platform health
/// gate is not fooled. When the flag is off the middleware is a transparent passthrough.
/// </summary>
/// <param name="next">The next middleware in the pipeline.</param>
/// <param name="featureFlagEvaluator">Runtime feature flag evaluator.</param>
public sealed class ChaosFaultInjectionMiddleware(
    RequestDelegate next,
    IFeatureFlagEvaluator featureFlagEvaluator)
{
    /// <summary>Request header that selects the fault kind and optional latency in milliseconds.</summary>
    public const string HeaderName = "X-Chaos-Fault";

    /// <summary>Maximum latency to inject, in milliseconds.</summary>
    private const int MaxLatencyMilliseconds = 10_000;

    /// <summary>Path prefix that must never be faulted (platform health gate).</summary>
    private static readonly PathString HealthCheckPath = new("/_healthcheck");

    /// <summary>Applies the requested fault, if any. <paramref name="faultState"/> is request-scoped, so it is
    /// injected per call rather than into this singleton middleware's constructor.</summary>
    public async Task InvokeAsync(HttpContext context, ChaosFaultState faultState)
    {
        if (IsHealthCheckPath(context.Request.Path))
        {
            await next(context);
            return;
        }

        if (!await IsFeatureEnabledAsync(context).ConfigureAwait(false))
        {
            await next(context);
            return;
        }

        var faultValue = context.Request.Headers[HeaderName].ToString();
        if (string.IsNullOrWhiteSpace(faultValue))
        {
            await next(context);
            return;
        }

        await ApplyFaultAsync(context, faultState, faultValue.Trim()).ConfigureAwait(false);
    }

    private static bool IsHealthCheckPath(PathString path) =>
        RequestPathPrefix.IsUnder(path, HealthCheckPath);

    private Task<bool> IsFeatureEnabledAsync(HttpContext context) =>
        featureFlagEvaluator.IsEnabledAsync(
            FeatureFlagNames.ChaosFaultInjection,
            context.User.Identity?.Name,
            context.RequestAborted);

    private const string ItemsKey = "ChaosFault";

    private async Task ApplyFaultAsync(HttpContext context, ChaosFaultState faultState, string faultValue)
    {
        if (TryParseLatency(faultValue, out var latencyMs))
        {
            faultState.Fault = "latency";
            faultState.LatencyMilliseconds = latencyMs;
            await Task.Delay(latencyMs, context.RequestAborted).ConfigureAwait(false);
            await next(context).ConfigureAwait(false);
            return;
        }

        if (faultValue == "error")
        {
            throw new ChaosInjectedException("error");
        }

        if (faultValue == "db")
        {
            context.Items[ItemsKey] = "db";
            await next(context).ConfigureAwait(false);
            return;
        }

        await next(context).ConfigureAwait(false);
    }

    private static bool TryParseLatency(string value, out int milliseconds)
    {
        if (value.StartsWith("latency:", StringComparison.Ordinal)
            && int.TryParse(value["latency:".Length..], out var parsed))
        {
            milliseconds = Math.Clamp(parsed, 0, MaxLatencyMilliseconds);
            return true;
        }

        milliseconds = 0;
        return false;
    }
}
