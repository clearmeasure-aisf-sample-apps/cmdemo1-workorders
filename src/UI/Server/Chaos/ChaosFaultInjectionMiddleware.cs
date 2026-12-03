using ClearMeasure.Bootcamp.Core.FeatureFlags;

namespace ClearMeasure.Bootcamp.UI.Server.Chaos;

/// <summary>
/// Injects chaos faults (latency, error, db) when the <c>chaos-fault-injection</c> feature flag is enabled and the
/// request carries the <c>X-Chaos-Fault</c> header. Never applies to <c>/_healthcheck</c> so the platform health
/// gate is not fooled. When the flag is off the middleware is a transparent passthrough.
/// </summary>
/// <param name="next">The next middleware in the pipeline.</param>
/// <param name="featureFlagEvaluator">Runtime feature flag evaluator.</param>
public sealed class ChaosFaultInjectionMiddleware(RequestDelegate next, IFeatureFlagEvaluator featureFlagEvaluator)
{
    /// <summary>Request header that selects the fault kind and optional latency in milliseconds.</summary>
    public const string HeaderName = "X-Chaos-Fault";

    /// <summary>Prefix that selects a latency fault followed by the delay in milliseconds.</summary>
    private const string LatencyPrefix = "latency:";

    /// <summary>Maximum latency to inject, in milliseconds.</summary>
    private const int MaxLatencyMilliseconds = 10_000;

    /// <summary>Path prefix that must never be faulted (platform health gate).</summary>
    private static readonly PathString HealthCheckPath = new("/_healthcheck");

    private const string ItemsKey = "ChaosFault";

    /// <summary>Resolves the fault for a request: empty for health checks, otherwise the (trimmed) header when the
    /// feature flag is enabled, else empty.</summary>
    private async Task<string> ResolveFaultAsync(HttpContext context) =>
        IsHealthCheckPath(context.Request.Path) ? string.Empty : await HeaderWhenEnabledAsync(context).ConfigureAwait(false);

    /// <summary>Returns the trimmed <c>X-Chaos-Fault</c> header when the feature flag is enabled, else empty.</summary>
    private async Task<string> HeaderWhenEnabledAsync(HttpContext context) =>
        await IsFeatureEnabledAsync(context).ConfigureAwait(false)
            ? context.Request.Headers[HeaderName].ToString().Trim()
            : string.Empty;

    /// <summary>Maps a raw fault value to a fault kind: <c>latency:...</c> becomes <c>latency</c>, anything else
    /// stays as-is.</summary>
    private static string KindOf(string fault) =>
        fault.StartsWith(LatencyPrefix, StringComparison.Ordinal) ? "latency" : fault;

    /// <summary>Maps each fault kind to its handler. The default entry is the transparent passthrough.</summary>
    private static readonly Dictionary<string, Func<ChaosFaultInjectionMiddleware, HttpContext, ChaosFaultState, string, Task>> Faults =
        new(StringComparer.Ordinal)
        {
            ["latency"] = (m, c, s, f) => m.LatencyAsync(c, s, f),
            ["error"] = (_, _, _, _) => throw new ChaosInjectedException("error"),
            ["db"] = (m, c, _, _) => m.DbAsync(c),
        };

    /// <summary>Passes the request to the next middleware unchanged.</summary>
    private Task PassThroughAsync(HttpContext context) => next(context);

    /// <summary>Dispatches the resolved fault to its handler, defaulting to the passthrough.</summary>
    private Task ApplyAsync(string fault, HttpContext context, ChaosFaultState faultState) =>
        Faults.GetValueOrDefault(KindOf(fault), (m, c, _, _) => m.PassThroughAsync(c))(this, context, faultState, fault);

    /// <summary>Applies the requested fault, if any. <paramref name="faultState"/> is request-scoped, so it is
    /// injected per call rather than into this singleton middleware's constructor.</summary>
    public async Task InvokeAsync(HttpContext context, ChaosFaultState faultState)
    {
        var fault = await ResolveFaultAsync(context).ConfigureAwait(false);
        await ApplyAsync(fault, context, faultState).ConfigureAwait(false);
    }

    private Task<bool> IsFeatureEnabledAsync(HttpContext context) =>
        featureFlagEvaluator.IsEnabledAsync(
            FeatureFlagNames.ChaosFaultInjection,
            context.User.Identity?.Name,
            context.RequestAborted);

    private static bool IsHealthCheckPath(PathString path) =>
        RequestPathPrefix.IsUnder(path, HealthCheckPath);

    /// <summary>Parses a <c>latency:...</c> fault value into a clamped delay in milliseconds, or null when the
    /// value is not a latency fault or the suffix is not an integer.</summary>
    private static int? ParseLatency(string fault) =>
        int.TryParse(fault[LatencyPrefix.Length..], out var parsed)
            ? Math.Clamp(parsed, 0, MaxLatencyMilliseconds)
            : null;

    private async Task LatencyAsync(HttpContext context, ChaosFaultState faultState, string fault)
    {
        var ms = ParseLatency(fault);
        if (ms is { } delay)
        {
            faultState.Fault = "latency";
            faultState.LatencyMilliseconds = delay;
            await Task.Delay(delay, context.RequestAborted).ConfigureAwait(false);
        }

        await next(context).ConfigureAwait(false);
    }

    private Task DbAsync(HttpContext context)
    {
        context.Items[ItemsKey] = "db";
        return next(context);
    }
}
