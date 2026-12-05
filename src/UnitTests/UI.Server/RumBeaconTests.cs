using ClearMeasure.Bootcamp.UI.Server.Rum;
using Shouldly;

namespace ClearMeasure.Bootcamp.UnitTests.UI.Server;

[TestFixture]
public class RumBeaconTests
{
    [Test]
    public void Should_BeEqual_WhenAllValuesMatch()
    {
        var a = new RumBeacon { Route = "/x/1", TtfbMs = 1, DomContentLoadedMs = 2, LoadMs = 3, LcpMs = 4, Cls = 0.5 };
        var b = new RumBeacon { Route = "/x/1", TtfbMs = 1, DomContentLoadedMs = 2, LoadMs = 3, LcpMs = 4, Cls = 0.5 };

        a.ShouldBe(b);
        a.GetHashCode().ShouldBe(b.GetHashCode());
    }

    [Test]
    public void Should_NotBeEqual_WhenAnyValueDiffers()
    {
        var a = new RumBeacon { Route = "/x/1", TtfbMs = 1 };

        a.ShouldNotBe(new RumBeacon { Route = "/x/2", TtfbMs = 1 });
        a.ShouldNotBe(new RumBeacon { Route = "/x/1", TtfbMs = 2 });
        a.ShouldNotBe(new RumBeacon { Route = "/x/1", DomContentLoadedMs = 3 });
        a.ShouldNotBe(new RumBeacon { Route = "/x/1", LoadMs = 4 });
        a.ShouldNotBe(new RumBeacon { Route = "/x/1", LcpMs = 5 });
        a.ShouldNotBe(new RumBeacon { Route = "/x/1", Cls = 0.1 });
    }
}
