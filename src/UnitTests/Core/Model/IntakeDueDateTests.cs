using ClearMeasure.Bootcamp.Core.Model.Intake;
using Shouldly;

namespace ClearMeasure.Bootcamp.UnitTests.Core.Model;

[TestFixture]
public class IntakeDueDateTests
{
    private static readonly DateOnly Today = new(2026, 12, 7);

    [Test]
    public void From_WhenDateIsWithinAYear_ReturnsTheDate()
    {
        var dueDate = IntakeDueDate.From("2026-12-11", Today);

        dueDate.Value.ShouldBe(new DateOnly(2026, 12, 11));
        dueDate.NeedsReview.ShouldBeFalse();
    }

    [Test]
    public void From_WhenDateIsToday_ReturnsToday()
    {
        var dueDate = IntakeDueDate.From("2026-12-07", Today);

        dueDate.Value.ShouldBe(Today);
        dueDate.NeedsReview.ShouldBeFalse();
    }

    [Test]
    public void From_WhenDateIsOneYearAndADayAhead_ReturnsTheDate()
    {
        var dueDate = IntakeDueDate.From("2027-12-08", Today);

        dueDate.Value.ShouldBe(new DateOnly(2027, 12, 8));
        dueDate.NeedsReview.ShouldBeFalse();
    }

    [TestCase(null)]
    [TestCase("")]
    [TestCase("   ")]
    public void From_WhenNoDateWasGiven_ReturnsNoDateWithoutReview(string? text)
    {
        var dueDate = IntakeDueDate.From(text, Today);

        dueDate.Value.ShouldBeNull();
        dueDate.NeedsReview.ShouldBeFalse();
    }

    [TestCase("next Friday")]
    [TestCase("2026-13-01")]
    [TestCase("2026-02-30")]
    [TestCase("12/11/2026")]
    [TestCase("2026-12-11T00:00:00")]
    public void From_WhenTextIsNotAnIsoDate_ReturnsNoDateFlaggedForReview(string text)
    {
        var dueDate = IntakeDueDate.From(text, Today);

        dueDate.Value.ShouldBeNull();
        dueDate.NeedsReview.ShouldBeTrue();
    }

    [Test]
    public void From_WhenDateIsInThePast_ReturnsNoDateFlaggedForReview()
    {
        var dueDate = IntakeDueDate.From("2026-12-06", Today);

        dueDate.Value.ShouldBeNull();
        dueDate.NeedsReview.ShouldBeTrue();
    }

    [Test]
    public void From_WhenDateIsMoreThanAYearAhead_ReturnsNoDateFlaggedForReview()
    {
        var dueDate = IntakeDueDate.From("2027-12-09", Today);

        dueDate.Value.ShouldBeNull();
        dueDate.NeedsReview.ShouldBeTrue();
    }

    [Test]
    public void Or_ReturnsTheCheckedDateWhenThereIsOneOtherwiseTheCurrentValue()
    {
        var current = new DateOnly(2026, 1, 2);

        new IntakeDueDate(new DateOnly(2026, 12, 11), false).Or(current).ShouldBe(new DateOnly(2026, 12, 11));
        new IntakeDueDate(null, true).Or(current).ShouldBe(current);
        new IntakeDueDate(null, false).Or(null).ShouldBeNull();
    }
}
