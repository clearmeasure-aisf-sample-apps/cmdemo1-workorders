using ClearMeasure.Bootcamp.UI.Server.Chaos;
using Shouldly;

namespace ClearMeasure.Bootcamp.UnitTests.UI.Server;

/// <summary>
/// Unit tests for <see cref="ChaosInjectedException"/>.
/// </summary>
[TestFixture]
public class ChaosInjectedExceptionTests
{
    [TestCase("error")]
    [TestCase("db")]
    public void Constructor_Should_SetMessage_WithFaultKind(string faultKind)
    {
        var ex = new ChaosInjectedException(faultKind);

        ex.Message.ShouldBe($"Chaos fault injected: {faultKind}");
    }
}
