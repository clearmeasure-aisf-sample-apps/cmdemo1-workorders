using ClearMeasure.Bootcamp.Core.Model.Intake;
using ClearMeasure.Bootcamp.UI.Shared.Models;
using Shouldly;

namespace ClearMeasure.Bootcamp.UnitTests.UI.Shared.Models;

[TestFixture]
public class IntakeOutcomeTests
{
    [Test]
    public void For_NoDraft_SaysTheRequestCouldNotBeRead()
    {
        var outcome = IntakeOutcome.For(null, TimeSpan.FromMilliseconds(1234));

        outcome.Message.ShouldBe("The request could not be read. Fill the form by hand.");
        outcome.LatencyText.ShouldBe("1.2 s");
    }

    [Test]
    public void For_Draft_SaysTheFormIsFilledWithTheCategory()
    {
        var outcome = IntakeOutcome.For(Draft(new IntakeDueDate(new DateOnly(2026, 12, 11), false)), TimeSpan.FromSeconds(2));

        outcome.Message.ShouldBe("Form filled. Review it before saving. Suggested category: Plumbing.");
        outcome.LatencyText.ShouldBe("2.0 s");
    }

    [Test]
    public void For_DraftWithDueDateToReview_FlagsTheDueDate()
    {
        var outcome = IntakeOutcome.For(Draft(new IntakeDueDate(null, true)), TimeSpan.Zero);

        outcome.Message.ShouldContain("Due date needs review");
    }

    private static WorkOrderIntakeDraft Draft(IntakeDueDate due) =>
        new() { Title = "Leaking sink", Description = "The sink leaks.", DueDate = due, Category = "Plumbing" };
}
