using ClearMeasure.Bootcamp.Core.Model;
using ClearMeasure.Bootcamp.Core.Model.FieldRules;

namespace ClearMeasure.Bootcamp.McpServer.Tools.Arguments;

/// <summary>
/// The arguments of create-work-order that describe the new draft. A description is required; the due date is an
/// optional <c>yyyy-MM-dd</c> date; priority and building follow <see cref="PriorityArgument"/> and
/// <see cref="BuildingArgument"/>.
/// </summary>
internal sealed record NewWorkOrderArguments
{
    public required string Title { get; init; }

    public required string Description { get; init; }

    public string? RoomNumber { get; init; }

    public string? DueDate { get; init; }

    public string? Instructions { get; init; }

    public string? Priority { get; init; }

    public string? Building { get; init; }

    private PriorityArgument? _priority;
    private BuildingArgument? _building;
    private (DateOnly? Value, string? Error)? _dueDateParse;

    private PriorityArgument ParsedPriority => _priority ??= PriorityArgument.Parse(Priority);

    private BuildingArgument ParsedBuilding => _building ??= BuildingArgument.Parse(Building);

    private (DateOnly? Value, string? Error) ParsedDueDate =>
        _dueDateParse ??= DatedWorkOrderScheduling.TryParseOptionalDueDate(DueDate, out var value, out var error)
            ? (value, null)
            : (null, error);

    /// <summary>
    /// The first validation error for these arguments, if any. Combines the title length, required description, and
    /// due-date, priority, and building parse results.
    /// </summary>
    public string? Error =>
        WorkOrderTitleRule.Validate(Title)
        ?? DescriptionError(Description)
        ?? DueDateError()
        ?? ParsedPriority.Error
        ?? ParsedBuilding.Error;

    /// <summary>Builds the draft work order from these arguments; call <see cref="Error"/> first.</summary>
    public WorkOrder ToDraft(Employee creator, string number)
    {
        return new WorkOrder
        {
            Title = Title,
            Description = Description,
            Instructions = Instructions,
            Creator = creator,
            Status = WorkOrderStatus.Draft,
            Number = number,
            RoomNumber = RoomNumber,
            DueDate = ParsedDueDate.Value,
            Priority = ParsedPriority.Value,
            Building = ParsedBuilding.Value
        };
    }

    /// <summary>A work-order description is required and at most <see cref="WorkOrderDescriptionRule.MaxLength"/> characters.</summary>
    public static string? DescriptionError(string? description) =>
        string.IsNullOrWhiteSpace(description)
            ? WorkOrderFieldMessages.DescriptionRequired
            : WorkOrderDescriptionRule.Validate(description);

    private string? DueDateError() => ParsedDueDate.Error;
}
