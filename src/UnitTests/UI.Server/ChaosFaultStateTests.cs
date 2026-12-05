using ClearMeasure.Bootcamp.UI.Server.Chaos;
using Shouldly;

namespace ClearMeasure.Bootcamp.UnitTests.UI.Server;

/// <summary>
/// Unit tests for <see cref="ChaosFaultState"/>.
/// </summary>
[TestFixture]
public class ChaosFaultStateTests
{
    [Test]
    public void NewState_Should_HaveNullFault_AndZeroLatency()
    {
        var state = new ChaosFaultState();

        state.Fault.ShouldBe(null);
        state.LatencyMilliseconds.ShouldBe(0);
    }

    [Test]
    public void State_Should_ReadBackSetValues()
    {
        var state = new ChaosFaultState { Fault = "db", LatencyMilliseconds = 500 };

        state.Fault.ShouldBe("db");
        state.LatencyMilliseconds.ShouldBe(500);
    }
}
