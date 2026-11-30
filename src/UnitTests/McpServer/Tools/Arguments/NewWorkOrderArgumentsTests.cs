using ClearMeasure.Bootcamp.Core.Model;
using ClearMeasure.Bootcamp.Core.Model.FieldRules;
using ClearMeasure.Bootcamp.McpServer.Tools.Arguments;
using Shouldly;

namespace ClearMeasure.Bootcamp.UnitTests.McpServer.Tools.Arguments;

[TestFixture]
public class NewWorkOrderArgumentsTests
{
    [Test]
    public void ShouldBuildADraft_WhenEveryArgumentIsValid()
    {
        var creator = WorkOrderToolMother.Creator();
        var arguments = new NewWorkOrderArguments
        {
            Title = "Fix the boiler",
            Description = "It is cold.",
            RoomNumber = "101",
            DueDate = "2027-03-01",
            Instructions = "Call first",
            Priority = "high",
            Building = " Annex "
        };

        var draft = arguments.ToDraft(creator, "WO-42");

        arguments.Error.ShouldBeNull();
        draft.Number.ShouldBe("WO-42");
        draft.Status.ShouldBe(WorkOrderStatus.Draft);
        draft.Creator.ShouldBe(creator);
        draft.DueDate.ShouldBe(new DateOnly(2027, 3, 1));
        draft.Priority.ShouldBe(WorkOrderPriority.High);
        draft.Building.ShouldBe("Annex");
    }

    [Test]
    public void ShouldDefaultTheOptionalFields_WhenTheyAreOmitted()
    {
        var arguments = new NewWorkOrderArguments { Title = "Fix the boiler", Description = "It is cold." };

        var draft = arguments.ToDraft(WorkOrderToolMother.Creator(), "WO-43");

        draft.DueDate.ShouldBeNull();
        draft.Priority.ShouldBe(WorkOrderPriority.Medium);
        draft.Building.ShouldBeNull();
    }

    [TestCase(" ", null, null, WorkOrderFieldMessages.DescriptionRequired)]
    [TestCase("It is cold.", "03/01/2027", null, "Invalid due date '03/01/2027'. Use yyyy-MM-dd.")]
    [TestCase("It is cold.", null, "Urgent", "Invalid priority 'Urgent'. Valid values are: Low, Medium, High.")]
    public void ShouldReportTheFirstError_WhenAnArgumentBreaksItsRule(string description, string? dueDate, string? priority, string expected)
    {
        var arguments = new NewWorkOrderArguments
        {
            Title = "Fix the boiler",
            Description = description,
            DueDate = dueDate,
            Priority = priority
        };

        var error = arguments.Error;

        error.ShouldBe(expected);
    }

    [Test]
    public void ShouldAgreeOnValidity_WhenErrorAndToDraftAreBothUsed()
    {
        var arguments = new NewWorkOrderArguments
        {
            Title = "Fix the boiler",
            Description = "It is cold.",
            DueDate = "2027-03-01",
            Priority = "high",
            Building = "Annex"
        };

        var draft = arguments.ToDraft(WorkOrderToolMother.Creator(), "WO-44");
        var error = arguments.Error;

        error.ShouldBeNull();
        draft.DueDate.ShouldBe(new DateOnly(2027, 3, 1));
        draft.Priority.ShouldBe(WorkOrderPriority.High);
        draft.Building.ShouldBe("Annex");
    }

    [Test]
    public void ShouldKeepTheHighPriorityAndBuilding_WhenBothAreValid()
    {
        var arguments = new NewWorkOrderArguments
        {
            Title = "Fix the boiler",
            Description = "It is cold.",
            Priority = "High",
            Building = "Annex"
        };

        var draft = arguments.ToDraft(WorkOrderToolMother.Creator(), "WO-45");

        arguments.Error.ShouldBeNull();
        draft.Priority.ShouldBe(WorkOrderPriority.High);
        draft.Building.ShouldBe("Annex");
    }

    [Test]
    public void ShouldReportTheBuildingError_WhenTheBuildingExceedsTheMaximum()
    {
        var arguments = new NewWorkOrderArguments
        {
            Title = "Fix the boiler",
            Description = "It is cold.",
            Building = new string('b', WorkOrderBuildingRule.MaxLength + 1)
        };

        var draft = arguments.ToDraft(WorkOrderToolMother.Creator(), "WO-46");

        arguments.Error.ShouldBe(WorkOrderBuildingRule.Message);
        draft.Building.ShouldBeNull();
        draft.Priority.ShouldBe(WorkOrderPriority.Medium);
    }

    [Test]
    public void ShouldReportThePriorityError_WhenThePriorityIsInvalid()
    {
        var arguments = new NewWorkOrderArguments
        {
            Title = "Fix the boiler",
            Description = "It is cold.",
            Priority = "Urgent",
            Building = " Annex "
        };

        var draft = arguments.ToDraft(WorkOrderToolMother.Creator(), "WO-47");

        arguments.Error.ShouldBe("Invalid priority 'Urgent'. Valid values are: Low, Medium, High.");
        draft.Priority.ShouldBe(WorkOrderPriority.Medium);
        draft.Building.ShouldBe("Annex");
    }

    [Test]
    public void ShouldRejectTheDescription_WhenItIsLongerThanTheMaximum()
    {
        var description = new string('d', WorkOrder.DescriptionMaxLength + 1);

        var error = NewWorkOrderArguments.DescriptionError(description);

        error.ShouldBe(WorkOrderDescriptionRule.Message);
    }

    [Test]
    public void ShouldReportTheTitleError_WhenTheTitleExceedsTheMaximum()
    {
        var arguments = new NewWorkOrderArguments
        {
            Title = new string('t', WorkOrderTitleRule.MaxLength + 1),
            Description = "It is cold."
        };

        arguments.Error.ShouldBe(WorkOrderTitleRule.Message);
    }

    [Test]
    public void ShouldReportNoTitleError_WhenTheTitleIsWithinTheMaximum()
    {
        var arguments = new NewWorkOrderArguments
        {
            Title = new string('t', WorkOrderTitleRule.MaxLength),
            Description = "It is cold."
        };

        arguments.Error.ShouldBeNull();
    }
}
