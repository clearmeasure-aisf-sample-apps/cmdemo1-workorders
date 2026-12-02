using ClearMeasure.Bootcamp.Core.Model;
using ClearMeasure.Bootcamp.Core.Model.FieldRules;
using ClearMeasure.Bootcamp.Core.Model.StateCommands;
using ClearMeasure.Bootcamp.Core.Services;
using FluentValidation;

// ReSharper disable UnusedType.Global -- Qodana C6 (#9039): discovered via FluentValidation's
// assembly-scan/DI reflection, not by direct reference; qodana.yaml exclude is documentation-only.
namespace ClearMeasure.Bootcamp.Core.Validation;

/// <summary>
/// Validator for <see cref="SaveDraftCommand"/>: rejects a work order title longer than
/// <see cref="WorkOrderTitleRule.MaxLength"/>, a changed room number entry longer than
/// <see cref="WorkOrderRoomNumberRule.EntryMaxLength"/>, a building longer than
/// <see cref="WorkOrderBuildingRule.MaxLength"/>, a floor longer than
/// <see cref="WorkOrderFloorRule.MaxLength"/> and a newly set due date earlier than today
/// in America/Chicago before it reaches persistence.
/// </summary>
public sealed class SaveDraftCommandValidator : AbstractValidator<SaveDraftCommand>
{
    public SaveDraftCommandValidator(TimeProvider timeProvider)
    {
        AddTitleAndDescriptionRules();
        AddChangedRoomNumberRule();
        AddBuildingAndFloorRules();
        AddDueDateRule(timeProvider);
    }

    /// <summary>The length rules for the two free-text fields of a draft.</summary>
    private void AddTitleAndDescriptionRules()
    {
        RuleFor(x => x.WorkOrder.Title)
            .MaximumLength(WorkOrderTitleRule.MaxLength)
            .WithMessage(WorkOrderTitleRule.Message);

        RuleFor(x => x.WorkOrder.Description)
            .MaximumLength(WorkOrderDescriptionRule.MaxLength)
            .WithMessage(WorkOrderDescriptionRule.Message);
    }

    /// <summary>
    /// The entry-length rule for a changed <see cref="WorkOrder.RoomNumber"/>: a stored legacy room number
    /// longer than the entry limit stays valid while it is untouched.
    /// </summary>
    private void AddChangedRoomNumberRule()
    {
        RuleFor(x => x.WorkOrder.RoomNumber)
            .MaximumLength(WorkOrderRoomNumberRule.EntryMaxLength)
            .WithMessage(WorkOrderRoomNumberRule.Message)
            .When(x => x.WorkOrder.RoomNumber != x.PreviousRoomNumber);
    }

    /// <summary>The length rules for where the work happens.</summary>
    private void AddBuildingAndFloorRules()
    {
        RuleFor(x => x.WorkOrder.Building)
            .MaximumLength(WorkOrderBuildingRule.MaxLength)
            .WithMessage(WorkOrderBuildingRule.Message);

        RuleFor(x => x.WorkOrder.Floor)
            .MaximumLength(WorkOrderFloorRule.MaxLength)
            .WithMessage(WorkOrderFloorRule.Message);
    }

    /// <summary>The rule refusing a due date newly set earlier than the church's today.</summary>
    private void AddDueDateRule(TimeProvider timeProvider)
    {
        RuleFor(x => x.WorkOrder.DueDate)
            .Must((command, dueDate) => !WorkOrder.IsNewlySetPastDueDate(
                dueDate,
                command.PreviousDueDate,
                ChurchTimeZone.Today(timeProvider)))
            .WithMessage(WorkOrder.DueDateInThePastMessage);
    }
}
