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

    // The cached parse results rely on the tool flow building this record once and only reading it afterwards
    // (see WorkOrderTools.CreateWorkOrder); the init properties must not be mutated after first read.

    private PriorityArgument? parsedPriority;

    private BuildingArgument? parsedBuilding;

    private bool dueDateParsed;

    private DateOnly? parsedDueDate;

    private string? dueDateError;

    /// <summary>
    /// The first validation error for these arguments, if any. Combines the required description rule with the
    /// due-date, priority, and building parse results.
    /// </summary>
    public string? Error =>
        DescriptionError(Description)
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
            DueDate = ParsedDueDate(),
            Priority = ParsedPriority.Value,
            Building = ParsedBuilding.Value
        };
    }

    /// <summary>A work-order description is required and at most <see cref="WorkOrderDescriptionRule.MaxLength"/> characters.</summary>
    public static string? DescriptionError(string? description) =>
        string.IsNullOrWhiteSpace(description)
            ? WorkOrderFieldRules.DescriptionRequired
            : WorkOrderDescriptionRule.Validate(description);

    /// <summary>
    /// The lazily parsed priority, parsed once from <see cref="Priority"/> and cached in <c>parsedPriority</c>.
    /// </summary>
    private PriorityArgument ParsedPriority => parsedPriority ??= PriorityArgument.Parse(Priority);

    /// <summary>
    /// The lazily parsed building, parsed once from <see cref="Building"/> and cached in <c>parsedBuilding</c>.
    /// </summary>
    private BuildingArgument ParsedBuilding => parsedBuilding ??= BuildingArgument.Parse(Building);

    private string? DueDateError()
    {
        ParsedDueDate();
        return dueDateError;
    }

    private DateOnly? ParsedDueDate()
    {
        if (!dueDateParsed)
        {
            DatedWorkOrderScheduling.TryParseOptionalDueDate(DueDate, out parsedDueDate, out dueDateError);
            dueDateParsed = true;
        }

        return parsedDueDate;
    }
}
