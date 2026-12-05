using ClearMeasure.Bootcamp.UI.Server.Rum;
using Shouldly;

namespace ClearMeasure.Bootcamp.UnitTests.UI.Server;

[TestFixture]
public class RumBeaconValidatorTests
{
    private static IEnumerable<object?[]> ValidCases() =>
    [
        ["/workorder/manage/123", 12.0, 34.0, 56.0, 78.0, 0.1, true],
        ["/", null, null, null, null, null, true],
        ["/x", 0.0, 0.0, 0.0, 0.0, 0.0, true],
        ["/x", 600000.0, 600000.0, 600000.0, 600000.0, 100.0, true]
    ];

    private static IEnumerable<object?[]> InvalidCases() =>
    [
        ["", null, null, null, null, null, false],
        ["workorder", null, null, null, null, null, false],
        ["/x", -1.0, null, null, null, null, false],
        ["/x", null, 600001.0, null, null, null, false],
        ["/x", null, null, 600001.0, null, null, false],
        ["/x", null, null, null, 600001.0, null, false],
        ["/x", null, null, null, null, 100.01, false],
        ["/x", null, null, null, null, -0.1, false]
    ];

    [TestCaseSource(nameof(ValidCases))]
    [TestCaseSource(nameof(InvalidCases))]
    public void IsValid_Should_ValidateRouteAndMetricRanges(object[] args)
    {
        var beacon = new RumBeacon
        {
            Route = (string)args[0],
            TtfbMs = (double?)args[1],
            DomContentLoadedMs = (double?)args[2],
            LoadMs = (double?)args[3],
            LcpMs = (double?)args[4],
            Cls = (double?)args[5]
        };
        var expected = (bool)args[6];

        RumBeaconValidator.IsValid(beacon).ShouldBe(expected);
    }

    [TestCase(200)]
    [TestCase(201)]
    public void IsValid_Should_EnforceRouteLengthLimit(int routeLength)
    {
        var beacon = new RumBeacon { Route = new string('/', routeLength) };

        RumBeaconValidator.IsValid(beacon).ShouldBe(routeLength <= 200);
    }
}
