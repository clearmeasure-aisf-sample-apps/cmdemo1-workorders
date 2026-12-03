using ClearMeasure.Bootcamp.DataAccess.Teeing;
using Shouldly;

namespace ClearMeasure.Bootcamp.UnitTests.DataAccess;

/// <summary>Tests for <see cref="TeeComparison.MismatchedKeys"/>.</summary>
public class TeeComparisonTests
{
    [Test]
    public void ShouldReturnEmpty_WhenControlAndCandidateAreEqual()
    {
        var control = new Dictionary<string, int> { ["Draft"] = 1, ["Complete"] = 2 };
        var candidate = new Dictionary<string, int> { ["Draft"] = 1, ["Complete"] = 2 };

        TeeComparison.MismatchedKeys(control, candidate).ShouldBeEmpty();
    }

    [Test]
    public void ShouldReturnKey_WhenValueDiffers()
    {
        var control = new Dictionary<string, int> { ["Draft"] = 1, ["Complete"] = 2 };
        var candidate = new Dictionary<string, int> { ["Draft"] = 5, ["Complete"] = 2 };

        TeeComparison.MismatchedKeys(control, candidate).ShouldBe(new[] { "Draft" });
    }

    [Test]
    public void ShouldReturnKey_WhenMissingOnOneSide()
    {
        var control = new Dictionary<string, int> { ["Draft"] = 1 };
        var candidate = new Dictionary<string, int> { ["Draft"] = 1, ["Cancelled"] = 0 };

        TeeComparison.MismatchedKeys(control, candidate).ShouldBe(new[] { "Cancelled" });
    }
}
