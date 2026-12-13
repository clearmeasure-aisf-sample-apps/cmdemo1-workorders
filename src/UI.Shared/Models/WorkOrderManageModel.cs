// ReSharper disable PropertyCanBeMadeInitOnly.Global -- Qodana P5 (#9440): NHibernate proxy / System.Text.Json set-by-convention requires mutable setters

using System.ComponentModel.DataAnnotations;
using ClearMeasure.Bootcamp.Core.Model;
using ClearMeasure.Bootcamp.Core.Model.FieldRules;
using ClearMeasure.Bootcamp.Core.Model.Intake;
using ClearMeasure.Bootcamp.Core.Services;
using ClearMeasure.Bootcamp.UI.Shared.Pages;

namespace ClearMeasure.Bootcamp.UI.Shared.Models;

public class WorkOrderManageModel : IValidatableObject
{
    /// <summary>The form for <paramref name="workOrder"/>, with its dates shown in the church time zone.</summary>
    public static WorkOrderManageModel For(EditMode mode, WorkOrder workOrder, TimeProvider clock, ChurchCalendar calendar) => new()
    {
        WorkOrder = workOrder,
        Mode = mode,
        WorkOrderNumber = workOrder.Number,
        CreatorFullName = workOrder.Creator!.DisplayName,
        AssignedToUserName = workOrder.Assignee?.UserName,
        Title = workOrder.Title,
        Description = workOrder.Description,
        Instructions = workOrder.Instructions,
        RoomNumber = workOrder.RoomNumber,
        OriginalRoomNumber = workOrder.RoomNumber,
        CreatedDate = ClientDateFormatter.Format(workOrder.CreatedDate),
        CreatedRelativeTime = RelativeTimeFormatter.Format(workOrder.CreatedDate, clock),
        AssignedDate = ClientDateFormatter.Format(workOrder.AssignedDate),
        CompletedDate = ClientDateFormatter.Format(workOrder.CompletedDate),
        DueDateInput = workOrder.DueDate,
        OriginalDueDate = workOrder.DueDate,
        ChurchToday = calendar.Today,
        Priority = workOrder.Priority,
        Building = workOrder.Building,
        Floor = workOrder.Floor,
        VendorId = workOrder.VendorId,
        DueDateDisplay = ClientDateFormatter.Format(workOrder.DueDate)
    };

    /// <summary>Copies the edited fields onto <paramref name="workOrder"/>; blank building and floor are cleared.</summary>
    public void ApplyTo(WorkOrder workOrder, Employee? assignee)
    {
        workOrder.Number = WorkOrderNumber;
        workOrder.Assignee = assignee;
        workOrder.Title = Title;
        workOrder.Description = Description;
        workOrder.Instructions = Instructions;
        workOrder.RoomNumber = RoomNumber;
        workOrder.DueDate = DueDateInput;
        workOrder.Priority = Priority;
        workOrder.Building = string.IsNullOrWhiteSpace(Building) ? null : Building.Trim();
        workOrder.Floor = string.IsNullOrWhiteSpace(Floor) ? null : Floor.Trim();
    }

    /// <summary>
    /// Pre-fills title, description, room, due date and assignee from an intake <paramref name="draft"/>. A draft
    /// field that is empty leaves the form field as it is, and an assignee who is not among
    /// <paramref name="assigneeUserNames"/> is not selected. The person still reviews and saves.
    /// </summary>
    public void ApplyIntake(WorkOrderIntakeDraft draft, IEnumerable<string> assigneeUserNames)
    {
        Title = draft.TitleWithin(WorkOrderTitleRule.MaxLength);
        Description = draft.Description;
        RoomNumber = draft.RoomOr(RoomNumber);
        DueDateInput = draft.DueDate.Or(DueDateInput);
        AssignedToUserName = draft.AssigneeIn(assigneeUserNames, AssignedToUserName);
    }

    public WorkOrder? WorkOrder { get; private set; }
    public EditMode Mode { get; private set; }

    public string? WorkOrderNumber { get; private init; }

    public string? CreatorFullName { get; private set; }

    public string? AssignedToUserName { get; set; }

    [Required, StringLength(WorkOrderTitleRule.MaxLength, ErrorMessage = WorkOrderTitleRule.Message)]
    [MinLength(WorkOrderTitleRule.MinimumTitleLength, ErrorMessage = WorkOrderTitleRule.MinimumMessage)]
    public string? Title { get; set; }

    [Required, StringLength(WorkOrderDescriptionRule.MaxLength, ErrorMessage = WorkOrderDescriptionRule.Message)]
    public string? Description { get; set; }

    [StringLength(WorkOrderInstructionsRule.MaxLength, ErrorMessage = WorkOrderInstructionsRule.Message)]
    public string? Instructions { get; set; }

    public bool IsReadOnly { get; set; }

    public string? AssignedDate { get; private set; }

    public string? CompletedDate { get; private set; }

    public string? CreatedDate { get; private set; }

    /// <summary>
    /// How long ago the work order was created, such as "3 days ago". Null when there is no created date.
    /// </summary>
    public string? CreatedRelativeTime { get; private init; }

    /// <summary>
    /// Optional due date bound to the native date picker. Null when unset.
    /// </summary>
    public DateOnly? DueDateInput { get; set; }

    /// <summary>
    /// Due date loaded with the work order. An unchanged value is allowed even when it is before today.
    /// </summary>
    public DateOnly? OriginalDueDate { get; private init; }

    /// <summary>
    /// Church calendar day the form validates against. Always set by <see cref="For"/>; required for past-due checks.
    /// </summary>
    private DateOnly ChurchToday { get; init; }

    /// <summary>
    /// Display text for the due date in the client culture's short-date pattern, when set.
    /// </summary>
    public string? DueDateDisplay { get; private set; }

    public string? RoomNumber { get; set; }

    /// <summary>
    /// The room number persisted on the work order when the model was filled.
    /// Used to skip entry-length validation when the room number is unchanged.
    /// </summary>
    public string? OriginalRoomNumber { get; set; }

    /// <summary>
    /// Priority chosen on the form. Defaults to Medium.
    /// </summary>
    public WorkOrderPriority Priority { get; set; } = WorkOrderPriority.Medium;

    /// <summary>
    /// Optional building the work happens in.
    /// </summary>
    [StringLength(WorkOrderBuildingRule.MaxLength, ErrorMessage = WorkOrderBuildingRule.Message)]
    public string? Building { get; set; }

    /// <summary>
    /// Optional floor the work happens on.
    /// </summary>
    [StringLength(WorkOrderFloorRule.MaxLength, ErrorMessage = WorkOrderFloorRule.Message)]
    public string? Floor { get; set; }

    /// <summary>Reason typed when shelving an in-progress work order.</summary>
    public string? ShelveReason { get; set; }

    /// <summary>
    /// The vendor the work order waits on, chosen from <see cref="SelectableVendorIds"/>.
    /// Null when no vendor is recorded.
    /// </summary>
    public Guid? VendorId { get; set; }

    /// <summary>
    /// Ids of the vendors that may be selected. Empty when vendor selection is unavailable, which
    /// skips the membership check.
    /// </summary>
    public IReadOnlyList<Guid> SelectableVendorIds { get; set; } = [];

    /// <summary>
    /// Records the selectable vendors and drops a selection that is no longer active, so the form
    /// never offers or keeps an invalid choice.
    /// </summary>
    public void ApplySelectableVendors(IReadOnlyList<Guid> selectableVendorIds)
    {
        SelectableVendorIds = selectableVendorIds;
        if (VendorId is not null && selectableVendorIds.Count > 0 && !selectableVendorIds.Contains(VendorId.Value))
        {
            VendorId = null;
        }
    }

    public IEnumerable<ValidationResult> Validate(ValidationContext context)
    {
        var roomError = WorkOrderRoomNumberRule.ValidateChanged(RoomNumber, OriginalRoomNumber);
        if (roomError != null)
        {
            yield return new ValidationResult(roomError, [nameof(RoomNumber)]);
        }

        if (WorkOrder.IsNewlySetPastDueDate(DueDateInput, OriginalDueDate, ChurchToday))
        {
            yield return new ValidationResult(
                WorkOrder.DueDateInThePastMessage,
                [nameof(DueDateInput)]);
        }

        if (VendorId is not null && SelectableVendorIds.Count > 0 && !SelectableVendorIds.Contains(VendorId.Value))
        {
            yield return new ValidationResult("Select an active vendor.", [nameof(VendorId)]);
        }
    }
}
