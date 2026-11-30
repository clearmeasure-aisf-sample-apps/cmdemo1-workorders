using ClearMeasure.Bootcamp.Core.Model;
using ClearMeasure.Bootcamp.Core.Model.FieldRules;
using ClearMeasure.Bootcamp.Core.Model.StateCommands;

namespace ClearMeasure.Bootcamp.McpServer.Tools.Arguments;

/// <summary>
/// The fields save-work-order may change on a draft. An omitted (null) field is left unchanged; a blank
/// description, instructions or room is stored empty; a blank due date clears it; a blank title is an error.
/// </summary>
internal sealed record SaveWorkOrderPatch
{
    public string? Title { get; init; }

    public string? Description { get; init; }

    public string? Instructions { get; init; }

    public RoomNumberPatch RoomNumber { get; init; }

    public DueDatePatch DueDate { get; init; }

    public string? ErrorFor(WorkOrder workOrder, Employee executingUser) =>
        DraftEditDenial.ForSave(workOrder, executingUser)
        ?? TitleError()
        ?? DescriptionError()
        ?? RoomNumber.ErrorFor(workOrder)
        ?? DueDate.Error;

    /// <summary>Applies the patch and returns the Save command, which records the room and due date it replaced.</summary>
    public SaveDraftCommand ApplyAsSave(WorkOrderRequestContext context)
    {
        var save = new SaveDraftCommand(context.WorkOrder, context.ExecutingUser)
        {
            PreviousRoomNumber = context.WorkOrder.RoomNumber,
            PreviousDueDate = context.WorkOrder.DueDate
        };
        ApplyTo(context.WorkOrder);
        return save;
    }

    public void ApplyTo(WorkOrder workOrder)
    {
        workOrder.Title = Title ?? workOrder.Title;
        workOrder.Description = Description == null ? workOrder.Description : BlankToEmpty(Description);
        workOrder.Instructions = Instructions == null ? workOrder.Instructions : BlankToEmpty(Instructions);
        RoomNumber.ApplyTo(workOrder);
        DueDate.ApplyTo(workOrder);
    }

    private string? TitleError() =>
        Title is not null && string.IsNullOrWhiteSpace(Title)
            ? WorkOrderFieldMessages.TitleFieldRequired
            : WorkOrderTitleRule.Validate(Title);

    private string? DescriptionError() => WorkOrderDescriptionRule.Validate(Description);

    private static string BlankToEmpty(string value) => string.IsNullOrWhiteSpace(value) ? string.Empty : value;
}
