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
        ?? PriorityArgument.Parse(Priority).Error
        ?? BuildingArgument.Parse(Building).Error;

    public WorkOrder ToDraft(Employee creator, string number)
    {
        DatedWorkOrderScheduling.TryParseOptionalDueDate(DueDate, out var dueDate, out _);
        return new WorkOrder
        {
            Title = Title,
            Description = Description,
            Instructions = Instructions,
            Creator = creator,
            Status = WorkOrderStatus.Draft,
            Number = number,
            RoomNumber = RoomNumber,
            DueDate = dueDate,
            Priority = PriorityArgument.Parse(Priority).Value,
            Building = BuildingArgument.Parse(Building).Value
        };
    }

    /// <summary>A work-order description is required and at most <see cref="WorkOrderDescriptionRule.MaxLength"/> characters.</summary>
    public static string? DescriptionError(string? description) =>
        string.IsNullOrWhiteSpace(description)
            ? WorkOrderFieldMessages.DescriptionRequired
            : WorkOrderDescriptionRule.Validate(description);

    private string? DueDateError() =>
        DatedWorkOrderScheduling.TryParseOptionalDueDate(DueDate, out _, out var error) ? null : error;
}
