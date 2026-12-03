namespace ClearMeasure.Bootcamp.UI.Server.Rum;

/// <summary>Validates <see cref="RumBeacon"/> payloads before they are recorded as metrics.</summary>
public static class RumBeaconValidator
{
    /// <summary>Maximum accepted route length in characters.</summary>
    private const int MaxRouteLength = 200;

    /// <summary>Maximum accepted timing value in milliseconds (10 minutes).</summary>
    private const double MaxMillis = 600_000;

    /// <summary>Maximum accepted Cumulative Layout Shift score.</summary>
    private const double MaxCls = 100;

    /// <summary>True when <paramref name="beacon"/> has a sane route and all metric values are null or in range.</summary>
    public static bool IsValid(RumBeacon beacon) =>
        HasValidRoute(beacon.Route)
        && InRange(beacon.TtfbMs, MaxMillis)
        && InRange(beacon.DomContentLoadedMs, MaxMillis)
        && InRange(beacon.LoadMs, MaxMillis)
        && InRange(beacon.LcpMs, MaxMillis)
        && InRange(beacon.Cls, MaxCls);

    private static bool HasValidRoute(string route) =>
        route.Length is > 0 and <= MaxRouteLength && route.StartsWith('/');

    private static bool InRange(double? value, double max) =>
        value is null || (value >= 0 && value <= max);
}
