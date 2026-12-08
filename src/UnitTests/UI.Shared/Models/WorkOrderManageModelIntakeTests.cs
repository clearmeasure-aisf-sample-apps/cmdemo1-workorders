using ClearMeasure.Bootcamp.Core.Model.FieldRules;
using ClearMeasure.Bootcamp.Core.Model.Intake;
using ClearMeasure.Bootcamp.UI.Shared.Models;
using Shouldly;

namespace ClearMeasure.Bootcamp.UnitTests.UI.Shared.Models;

[TestFixture]
public class WorkOrderManageModelIntakeTests
{
    private static readonly string[] Assignees = ["", "nick", "jpalermo"];

    [Test]
    public void ApplyIntake_FillsTheFieldsTheDraftHas()
    {
        var model = new WorkOrderManageModel();
        var draft = Draft(room: "12", due: new IntakeDueDate(new DateOnly(2026, 12, 11), false), assignee: "nick");

        model.ApplyIntake(draft, Assignees);

        model.Title.ShouldBe("Leaking sink");
        model.Description.ShouldBe("The sink leaks.");
        model.RoomNumber.ShouldBe("12");
        model.DueDateInput.ShouldBe(new DateOnly(2026, 12, 11));
        model.AssignedToUserName.ShouldBe("nick");
    }

    [Test]
    public void ApplyIntake_LeavesRoomAndDueDateAloneWhenTheDraftHasNone()
    {
        var model = new WorkOrderManageModel { RoomNumber = "7", DueDateInput = new DateOnly(2026, 1, 2) };

        model.ApplyIntake(Draft(due: new IntakeDueDate(null, true)), Assignees);

        model.RoomNumber.ShouldBe("7");
        model.DueDateInput.ShouldBe(new DateOnly(2026, 1, 2));
    }

    [TestCase("NICK", "NICK")]
    [TestCase("stranger", "jpalermo")]
    [TestCase(null, "jpalermo")]
    public void ApplyIntake_SelectsOnlyAnAssigneeFromTheList(string? fromDraft, string expected)
    {
        var model = new WorkOrderManageModel { AssignedToUserName = "jpalermo" };

        model.ApplyIntake(Draft(assignee: fromDraft), Assignees);

        model.AssignedToUserName.ShouldBe(expected);
    }

    [Test]
    public void ApplyIntake_TruncatesATitleLongerThanTheRuleAllows()
    {
        var model = new WorkOrderManageModel();

        model.ApplyIntake(Draft(title: new string('T', WorkOrderTitleRule.MaxLength + 20)), Assignees);

        model.Title.ShouldNotBeNull().Length.ShouldBe(WorkOrderTitleRule.MaxLength);
    }

    private static WorkOrderIntakeDraft Draft(
        string title = "Leaking sink", string? room = null, IntakeDueDate due = default, string? assignee = null) =>
        new()
        {
            Title = title,
            Description = "The sink leaks.",
            RoomNumber = room,
            DueDate = due,
            AssigneeUserName = assignee,
            Category = "Plumbing"
        };
}
