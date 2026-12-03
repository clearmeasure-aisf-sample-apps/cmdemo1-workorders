using System.Diagnostics.Metrics;
using ClearMeasure.Bootcamp.UI.Server.Rum;
using Shouldly;

namespace ClearMeasure.Bootcamp.UnitTests.UI.Server;

[TestFixture]
public class RumMetricsTests
{
    [Test]
    public void Record_Should_PublishTtfbWithNormalizedRoute_WhenBeaconHasTtfb()
    {
        using var listener = new RumMeterListener();

        RumMetrics.Record(new RumBeacon { Route = "/x/5", TtfbMs = 12 });

        var measurement = listener.Measurements.Single(m => m.Instrument == "rum.ttfb");
        measurement.Value.ShouldBe(12);
        measurement.Tags["route"].ShouldBe("/x/{id}");
    }

    [Test]
    public void Record_Should_PublishAllPresentMetrics_WhenBeaconHasEveryValue()
    {
        using var listener = new RumMeterListener();

        RumMetrics.Record(new RumBeacon { Route = "/x", TtfbMs = 1, DomContentLoadedMs = 2, LoadMs = 3, LcpMs = 4, Cls = 0.5 });

        listener.Measurements.Select(m => m.Instrument).OrderBy(i => i, StringComparer.Ordinal).ShouldBe(
            ["rum.cls", "rum.dom_content_loaded", "rum.lcp", "rum.load", "rum.ttfb"]);
    }

    [Test]
    public void Record_Should_NotPublishAnything_WhenBeaconHasNoValues()
    {
        using var listener = new RumMeterListener();

        RumMetrics.Record(new RumBeacon { Route = "/x" });

        listener.Measurements.ShouldBeEmpty();
    }

    private sealed class RumMeterListener : IDisposable
    {
        private readonly MeterListener _listener = new();
        private readonly List<(string Instrument, double Value, Dictionary<string, string?> Tags)> _measurements = [];

        /// <summary>Every recorded measurement on the RUM meter.</summary>
        public IReadOnlyList<(string Instrument, double Value, Dictionary<string, string?> Tags)> Measurements => _measurements;

        public RumMeterListener()
        {
            _listener.InstrumentPublished = (instrument, listener) =>
            {
                if (instrument.Meter.Name == "ClearMeasure.Bootcamp.Rum")
                {
                    listener.EnableMeasurementEvents(instrument);
                }
            };
            _listener.SetMeasurementEventCallback<double>(OnMeasurement);
            _listener.Start();
        }

        private void OnMeasurement(Instrument instrument, double value, ReadOnlySpan<KeyValuePair<string, object?>> tags, object? state)
        {
            var dict = tags.ToArray().ToDictionary(t => t.Key, t => t.Value?.ToString());
            _measurements.Add((instrument.Name, value, dict));
        }

        public void Dispose() => _listener.Dispose();
    }
}
