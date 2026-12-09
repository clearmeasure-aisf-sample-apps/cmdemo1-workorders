using ClearMeasure.Bootcamp.UI.Shared;
using Shouldly;

namespace ClearMeasure.Bootcamp.UnitTests.UI.Shared;

[TestFixture]
public class CopyrightNoticeTests
{
    [TestCase(2026, 2027)]
    [TestCase(2027, 2027)]
    [TestCase(2028, 2028)]
    public void ShouldReturnClockYear_NeverEarlierThan2027(int clockYear, int expected)
    {
        var clock = new StubClock(new DateTimeOffset(clockYear, 6, 1, 0, 0, 0, TimeSpan.Zero));

        CopyrightNotice.Year(clock).ShouldBe(expected);
    }

    private sealed class StubClock(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }
}
