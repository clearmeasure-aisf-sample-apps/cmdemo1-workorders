using ClearMeasure.Bootcamp.Core.Model;
using ClearMeasure.Bootcamp.Core.Model.FieldRules;
using ClearMeasure.Bootcamp.Core.Model.StateCommands;
using ClearMeasure.Bootcamp.Core.Services;
using ClearMeasure.Bootcamp.Core.Services.Impl;
using ClearMeasure.Bootcamp.Core.Validation;
using FluentValidation.TestHelper;
using Shouldly;

namespace ClearMeasure.Bootcamp.UnitTests.Core.Validation;

[TestFixture]
public class SaveDraftCommandValidatorTests
{
    private SaveDraftCommandValidator _validator = null!;

    [SetUp]
    public void SetUp()
    {
        _validator = new SaveDraftCommandValidator(TimeProvider.System);
    }

    [Test]
    public void ShouldPass_WhenTitleIsAtMaxLength()
    {
        var command = CreateCommand(new string('T', WorkOrder.TitleMaxLength));

        var result = _validator.TestValidate(command);

        result.IsValid.ShouldBeTrue();
    }

    [Test]
    public void ShouldFail_WhenTitleExceedsMaxLength()
    {
        var command = CreateCommand(new string('T', WorkOrder.TitleMaxLength + 1));

        var result = _validator.TestValidate(command);

        result.ShouldHaveValidationErrorFor(x => x.WorkOrder.Title)
            .WithErrorMessage(WorkOrderTitleRule.Message);
    }

    [TestCase("a")]
    [TestCase("fix")]
    [TestCase("help")]
    [TestCase("  ab  ")]
    public void ShouldFail_WhenTitleIsBelowMinimumLength(string title)
    {
        var command = CreateCommand(title);

        var result = _validator.TestValidate(command);

        result.ShouldHaveValidationErrorFor(x => x.WorkOrder.Title)
            .WithErrorMessage(WorkOrderTitleRule.MinimumMessage);
    }

    [Test]
    public void ShouldPass_WhenTitleIsExactlyMinimumLength()
    {
        var command = CreateCommand(new string('T', WorkOrderTitleRule.MinimumTitleLength));

        var result = _validator.TestValidate(command);

        result.IsValid.ShouldBeTrue();
    }

    [Test]
    public void ShouldPass_WhenTitleIsNull()
    {
        var command = CreateCommand(null);

        var result = _validator.TestValidate(command);

        result.IsValid.ShouldBeTrue();
    }

    [Test]
    public void ShouldPass_WhenDescriptionIsAtMaxLength()
    {
        var creator = new Employee("creator1", "Creator", "One", "creator1@example.com");
        var command = new SaveDraftCommand(
            new WorkOrder
            {
                Title = "Title",
                Description = new string('D', WorkOrder.DescriptionMaxLength),
                Creator = creator
            },
            creator);

        var result = _validator.Validate(command);

        result.IsValid.ShouldBeTrue();
    }

    [Test]
    public void ShouldFail_WhenDescriptionExceedsMaxLength()
    {
        var creator = new Employee("creator1", "Creator", "One", "creator1@example.com");
        var command = new SaveDraftCommand(
            new WorkOrder
            {
                Title = "Title",
                Description = new string('D', WorkOrder.DescriptionMaxLength + 1),
                Creator = creator
            },
            creator);

        var result = _validator.Validate(command);

        result.IsValid.ShouldBeFalse();
        result.Errors.ShouldContain(e => e.PropertyName == "WorkOrder.Description");
    }

    [Test]
    public void ShouldPass_WhenDescriptionIsNull()
    {
        var creator = new Employee("creator1", "Creator", "One", "creator1@example.com");
        var command = new SaveDraftCommand(
            new WorkOrder { Title = "Title", Description = null, Creator = creator },
            creator);

        var result = _validator.Validate(command);

        result.IsValid.ShouldBeTrue();
    }

    [Test]
    public void ShouldPass_WhenRoomNumberIsAtEntryMaxLength()
    {
        var roomNumber = new string('R', WorkOrder.RoomNumberEntryMaxLength);
        var command = new SaveDraftCommand(
            new WorkOrder { Title = "Title", RoomNumber = roomNumber, Creator = new Employee("c", "C", "O", "c@e.com") },
            new Employee("c", "C", "O", "c@e.com"))
        { PreviousRoomNumber = null };

        var result = _validator.TestValidate(command);

        result.IsValid.ShouldBeTrue();
    }

    [Test]
    public void ShouldFail_WhenRoomNumberExceedsEntryMaxLength()
    {
        var roomNumber = new string('R', WorkOrder.RoomNumberEntryMaxLength + 1);
        var command = new SaveDraftCommand(
            new WorkOrder { Title = "Title", RoomNumber = roomNumber, Creator = new Employee("c", "C", "O", "c@e.com") },
            new Employee("c", "C", "O", "c@e.com"))
        { PreviousRoomNumber = null };

        var result = _validator.TestValidate(command);

        result.ShouldHaveValidationErrorFor(x => x.WorkOrder.RoomNumber)
            .WithErrorMessage(WorkOrderRoomNumberRule.Message);
    }

    [Test]
    public void ShouldPass_WhenRoomNumberUnchangedAndLong()
    {
        var longRoomNumber = new string('R', WorkOrder.RoomNumberMaxLength);
        var command = new SaveDraftCommand(
            new WorkOrder { Title = "Title", RoomNumber = longRoomNumber, Creator = new Employee("c", "C", "O", "c@e.com") },
            new Employee("c", "C", "O", "c@e.com"))
        { PreviousRoomNumber = longRoomNumber };

        var result = _validator.TestValidate(command);

        result.IsValid.ShouldBeTrue();
    }

    [Test]
    public void ShouldFail_WhenFormSaveChangesRoomNumberBeyondEntryMaxLength()
    {
        var creator = new Employee("c", "C", "O", "c@e.com");
        var workOrder = new WorkOrder
        {
            Title = "Title",
            RoomNumber = "A",
            Status = WorkOrderStatus.Draft,
            Creator = creator
        };
        workOrder.RoomNumber = new string('R', WorkOrder.RoomNumberEntryMaxLength + 1);

        var command = (SaveDraftCommand)SaveDraftCommand.WithPreviousRoomNumber(
            new StateCommandList().GetMatchingCommand(workOrder, creator, SaveDraftCommand.Name),
            "A");

        var result = _validator.TestValidate(command);

        result.IsValid.ShouldBeFalse();
        result.ShouldHaveValidationErrorFor(x => x.WorkOrder.RoomNumber)
            .WithErrorMessage(WorkOrderRoomNumberRule.Message);
    }

    [Test]
    public void ShouldPass_WhenBuildingIsAtMaxLength()
    {
        var command = CreateCommandWithBuilding(new string('B', WorkOrder.BuildingMaxLength));

        var result = _validator.TestValidate(command);

        result.IsValid.ShouldBeTrue();
    }

    [Test]
    public void ShouldFail_WhenBuildingExceedsMaxLength()
    {
        var command = CreateCommandWithBuilding(new string('B', WorkOrder.BuildingMaxLength + 1));

        var result = _validator.TestValidate(command);

        result.ShouldHaveValidationErrorFor(x => x.WorkOrder.Building)
            .WithErrorMessage(WorkOrderBuildingRule.Message);
    }

    [Test]
    public void ShouldPass_WhenBuildingIsNull()
    {
        var command = CreateCommandWithBuilding(null);

        var result = _validator.TestValidate(command);

        result.IsValid.ShouldBeTrue();
    }

    [Test]
    public void ShouldPass_WhenBuildingIsEmpty()
    {
        var command = CreateCommandWithBuilding(string.Empty);

        var result = _validator.TestValidate(command);

        result.IsValid.ShouldBeTrue();
    }

    [Test]
    public void ShouldPass_WhenFloorIsAtMaxLength()
    {
        var command = CreateCommandWithFloor(new string('F', WorkOrder.FloorMaxLength));

        var result = _validator.TestValidate(command);

        result.IsValid.ShouldBeTrue();
    }

    [Test]
    public void ShouldFail_WhenFloorExceedsMaxLength()
    {
        var command = CreateCommandWithFloor(new string('F', WorkOrder.FloorMaxLength + 1));

        var result = _validator.TestValidate(command);

        result.ShouldHaveValidationErrorFor(x => x.WorkOrder.Floor)
            .WithErrorMessage(WorkOrderFloorRule.Message);
    }

    [Test]
    public void ShouldPass_WhenFloorIsNull()
    {
        var command = CreateCommandWithFloor(null);

        var result = _validator.TestValidate(command);

        result.IsValid.ShouldBeTrue();
    }

    [Test]
    public void ShouldFail_WhenDueDateIsBeforeToday()
    {
        var clock = ChurchClock.NoonUtcOn(2026, 8, 29);
        var today = ChurchTimeZone.Today(clock);
        var validator = new SaveDraftCommandValidator(clock);
        var command = CreateCommandWithDueDate(today.AddDays(-1));

        var result = validator.TestValidate(command);

        result.ShouldHaveValidationErrorFor(x => x.WorkOrder.DueDate)
            .WithErrorMessage(WorkOrder.DueDateInThePastMessage);
    }

    [Test]
    public void ShouldPass_WhenDueDateIsToday()
    {
        var clock = ChurchClock.NoonUtcOn(2026, 8, 29);
        var validator = new SaveDraftCommandValidator(clock);
        var command = CreateCommandWithDueDate(ChurchTimeZone.Today(clock));

        validator.TestValidate(command).IsValid.ShouldBeTrue();
    }

    [Test]
    public void ShouldPass_WhenDueDateIsInTheFuture()
    {
        var clock = ChurchClock.NoonUtcOn(2026, 8, 29);
        var validator = new SaveDraftCommandValidator(clock);
        var command = CreateCommandWithDueDate(ChurchTimeZone.Today(clock).AddDays(2));

        validator.TestValidate(command).IsValid.ShouldBeTrue();
    }

    [Test]
    public void ShouldPass_WhenDueDateIsNull()
    {
        var validator = new SaveDraftCommandValidator(ChurchClock.NoonUtcOn(2026, 8, 29));
        var command = CreateCommandWithDueDate(null);

        validator.TestValidate(command).IsValid.ShouldBeTrue();
    }

    [Test]
    public void ShouldPass_WhenPastDueDateIsUnchanged()
    {
        var clock = ChurchClock.NoonUtcOn(2026, 8, 29);
        var past = ChurchTimeZone.Today(clock).AddDays(-5);
        var validator = new SaveDraftCommandValidator(clock);
        var command = CreateCommandWithDueDate(past) with { PreviousDueDate = past };

        validator.TestValidate(command).IsValid.ShouldBeTrue();
    }

    [Test]
    public void ShouldFail_WhenPastDueDateChangesToAnotherPastDate()
    {
        var clock = ChurchClock.NoonUtcOn(2026, 8, 29);
        var today = ChurchTimeZone.Today(clock);
        var validator = new SaveDraftCommandValidator(clock);
        var command = CreateCommandWithDueDate(today.AddDays(-1)) with { PreviousDueDate = today.AddDays(-4) };

        var result = validator.TestValidate(command);

        result.ShouldHaveValidationErrorFor(x => x.WorkOrder.DueDate)
            .WithErrorMessage(WorkOrder.DueDateInThePastMessage);
    }

    private static SaveDraftCommand CreateCommand(string? title)
    {
        var creator = new Employee("creator1", "Creator", "One", "creator1@example.com");
        var workOrder = new WorkOrder { Title = title, Creator = creator };
        return new SaveDraftCommand(workOrder, creator);
    }

    private static SaveDraftCommand CreateCommandWithBuilding(string? building)
    {
        var creator = new Employee("creator1", "Creator", "One", "creator1@example.com");
        var workOrder = new WorkOrder { Title = "Title", Building = building, Creator = creator };
        return new SaveDraftCommand(workOrder, creator);
    }

    private static SaveDraftCommand CreateCommandWithFloor(string? floor)
    {
        var creator = new Employee("creator1", "Creator", "One", "creator1@example.com");
        var workOrder = new WorkOrder { Title = "Title", Floor = floor, Creator = creator };
        return new SaveDraftCommand(workOrder, creator);
    }

    private static SaveDraftCommand CreateCommandWithDueDate(DateOnly? dueDate)
    {
        var creator = new Employee("creator1", "Creator", "One", "creator1@example.com");
        var workOrder = new WorkOrder { Title = "Title", DueDate = dueDate, Creator = creator };
        return new SaveDraftCommand(workOrder, creator);
    }
}
