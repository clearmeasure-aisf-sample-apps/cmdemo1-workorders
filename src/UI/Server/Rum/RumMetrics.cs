using System.Diagnostics.Metrics;

namespace ClearMeasure.Bootcamp.UI.Server.Rum;

/// <summary>Records <see cref="RumBeacon"/> payloads as OpenTelemetry histogram metrics.</summary>
public static class RumMetrics
{
    /// <summary>OpenTelemetry meter name for all RUM metrics.</summary>
    private const string MeterName = "ClearMeasure.Bootcamp.Rum";

    private static readonly Meter Meter = new(MeterName);
    private static readonly Histogram<double> Ttfb = Meter.CreateHistogram<double>("rum.ttfb", "ms");
    private static readonly Histogram<double> DomContentLoaded = Meter.CreateHistogram<double>("rum.dom_content_loaded", "ms");
    private static readonly Histogram<double> Load = Meter.CreateHistogram<double>("rum.load", "ms");
    private static readonly Histogram<double> Lcp = Meter.CreateHistogram<double>("rum.lcp", "ms");
    private static readonly Histogram<double> Cls = Meter.CreateHistogram<double>("rum.cls");

    /// <summary>Records each non-null metric of <paramref name="beacon"/> tagged with the normalized route.</summary>
    public static void Record(RumBeacon beacon)
    {
        var tags = new KeyValuePair<string, object?>[] { new("route", RumRouteNormalizer.Normalize(beacon.Route)) };
        Record(Ttfb, beacon.TtfbMs, tags);
        Record(DomContentLoaded, beacon.DomContentLoadedMs, tags);
        Record(Load, beacon.LoadMs, tags);
        Record(Lcp, beacon.LcpMs, tags);
        Record(Cls, beacon.Cls, tags);
    }

    private static void Record(Histogram<double> histogram, double? value, KeyValuePair<string, object?>[] tags)
    {
        if (value is not null)
        {
            histogram.Record(value.Value, tags);
        }
    }
}
