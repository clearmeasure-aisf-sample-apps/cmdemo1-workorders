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

    public string? Error =>
        DescriptionError(Description)
        ?? DueDateError()
        ?? ParsedPriority.Error
        ?? ParsedBuilding.Error;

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
            DueDate = ParsedDueDate,
            Priority = ParsedPriority.Value,
            Building = ParsedBuilding.Value
        };
    }

    /// <summary>A work-order description is required and at most <see cref="WorkOrderDescriptionRule.MaxLength"/> characters.</summary>
    public static string? DescriptionError(string? description) =>
        string.IsNullOrWhiteSpace(description)
            ? WorkOrderFieldMessages.DescriptionRequired
            : WorkOrderDescriptionRule.Validate(description);

    private Lazy<PriorityArgument>? _parsedPriority;
    private Lazy<BuildingArgument>? _parsedBuilding;
    private Lazy<(DateOnly? Date, string? Error)>? _parsedDueDate;

    private PriorityArgument ParsedPriority => (_parsedPriority ??= new(PriorityArgument.Parse(Priority))).Value;
    private BuildingArgument ParsedBuilding => (_parsedBuilding ??= new(BuildingArgument.Parse(Building))).Value;
    private (DateOnly? Date, string? Error) ParsedDueDateTuple =>
        (_parsedDueDate ??= new(() =>
            DatedWorkOrderScheduling.TryParseOptionalDueDate(DueDate, out var date, out var error)
                ? (date, null)
                : (default, error))).Value;

    private DateOnly? ParsedDueDate => ParsedDueDateTuple.Date;

    private string? DueDateError() => ParsedDueDateTuple.Error;
}
