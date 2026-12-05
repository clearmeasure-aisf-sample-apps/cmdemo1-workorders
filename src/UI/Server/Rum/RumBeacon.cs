namespace ClearMeasure.Bootcamp.UI.Server.Rum;

/// <summary>
/// One browser real-user-monitoring sample: the navigated route plus timing and layout metrics in milliseconds.
/// </summary>
public sealed record RumBeacon
{
    /// <summary>The browser route, e.g. <c>/workorder/manage/123</c>.</summary>
    public required string Route { get; init; }

    /// <summary>Time to first byte in milliseconds, if measured.</summary>
    public double? TtfbMs { get; init; }

    /// <summary>DOMContentLoaded in milliseconds, if measured.</summary>
    public double? DomContentLoadedMs { get; init; }

    /// <summary>Window load in milliseconds, if measured.</summary>
    public double? LoadMs { get; init; }

    /// <summary>Largest Contentful Paint in milliseconds, if measured.</summary>
    public double? LcpMs { get; init; }

    /// <summary>Cumulative Layout Shift score, if measured.</summary>
    public double? Cls { get; init; }
}
