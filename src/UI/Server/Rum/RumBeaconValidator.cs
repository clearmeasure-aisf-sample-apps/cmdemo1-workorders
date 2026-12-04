using System.Text.RegularExpressions;

namespace ClearMeasure.Bootcamp.UI.Server.Rum;

/// <summary>Validates <see cref="RumBeacon"/> payloads before they are recorded as metrics.</summary>
public static class RumBeaconValidator
{
    /// <summary>Shape of an accepted route: starts with '/' and is at most 200 characters.</summary>
    private static readonly Regex RouteShape = new("^/.{0,199}$", RegexOptions.Singleline);

    /// <summary>Maximum accepted timing value in milliseconds (10 minutes).</summary>
    private const double MaxMillis = 600_000;

    /// <summary>Maximum accepted Cumulative Layout Shift score.</summary>
    private const double MaxCls = 100;

    /// <summary>True when <paramref name="beacon"/> has a sane route and all metric values are null or in range.</summary>
    public static bool IsValid(RumBeacon beacon) =>
        RouteAndTimingsValid(beacon) && InRange(beacon.Cls, MaxCls);

    /// <summary>True when the route and all four timing values are acceptable.</summary>
    private static bool RouteAndTimingsValid(RumBeacon beacon) =>
        HasValidRoute(beacon.Route) && TimingsInRange(beacon);

    /// <summary>True when every timing value is null or in range.</summary>
    private static bool TimingsInRange(RumBeacon beacon) =>
        new[] { beacon.TtfbMs, beacon.DomContentLoadedMs, beacon.LoadMs, beacon.LcpMs }.All(value => InRange(value, MaxMillis));

    /// <summary>True when the route starts with '/' and is 1..200 characters.</summary>
    private static bool HasValidRoute(string route) =>
        RouteShape.IsMatch(route);

    /// <summary>True when <paramref name="value"/> is null or lies within [0, <paramref name="max"/>].</summary>
    private static bool InRange(double? value, double max) =>
        value is not { } number || Math.Abs(number - Math.Clamp(number, 0, max)) < 1e-9;
}
