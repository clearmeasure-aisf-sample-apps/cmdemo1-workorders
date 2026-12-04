using ClearMeasure.Bootcamp.UI.Shared.Models;
using Shouldly;

namespace ClearMeasure.Bootcamp.UnitTests.UI.Shared.Models;

[TestFixture]
public class AssigneeOptionTests
{
    [Test]
    public void Suggested_Should_DefaultToFalse()
    {
        var option = new AssigneeOption("fulfiller-1", "Fulfiller One");

        option.Suggested.ShouldBeFalse();
    }

    [Test]
    public void Records_WithSameValues_Should_BeEqual()
    {
        var first = new AssigneeOption("fulfiller-1", "Fulfiller One", true);
        var second = new AssigneeOption("fulfiller-1", "Fulfiller One", true);

        first.ShouldBe(second);
    }
}
