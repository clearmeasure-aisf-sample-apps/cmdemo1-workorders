using MediatR;

namespace ClearMeasure.Bootcamp.Core.Model.StateCommands;

/// <summary>
/// Creates multiple dated, assigned work orders in a single transaction.
/// </summary>
public record CreateDatedWorkOrdersCommand(
    string CreatorUsername,
    string AssigneeUsername,
    [property: ExcludeFromBusActivity] string Title,
    [property: ExcludeFromBusActivity] string Description,
    IReadOnlyList<DateOnly> DueDates) : IRequest<CreateDatedWorkOrdersResult>, IRemotableRequest
{
    /// <summary>
    /// Maximum work orders allowed in one transactional create.
    /// </summary>
    public const int MaximumBatchSize = 10;

    /// <summary>User-visible message when the due-date list is empty.</summary>
    public const string AtLeastOneDueDateRequired = "At least one due date is required.";

    /// <summary>User-visible message when the due-date list is larger than <see cref="MaximumBatchSize"/>.</summary>
    public const string BatchCannotExceed = "A dated work-order batch cannot exceed 10 dates.";

    /// <summary>FluentValidation wording when the due-date list is larger than <see cref="MaximumBatchSize"/>.</summary>
    public static readonly string DueDatesCannotExceed = $"At most {MaximumBatchSize} due dates are allowed.";

    /// <summary>
    /// In-process DueDates empty / over-ten checks (#1824) with master's Failed messages. Shape
    /// rules (usernames, title, description) run in the handler via the injected
    /// <c>CreateDatedWorkOrdersCommandValidator</c>. An empty list means the handler may continue
    /// with shape validation and employee lookup. Callers receive failures as
    /// <see cref="CreateDatedWorkOrdersResult.Failed"/> — never a FluentValidation exception.
    /// </summary>
    public IReadOnlyList<string> FindRuleViolations()
    {
        if (DueDates.Count == 0)
        {
            return [AtLeastOneDueDateRequired];
        }

        return DueDates.Count > MaximumBatchSize ? [BatchCannotExceed] : [];
    }
}

/// <summary>
/// Result of a transactional dated work-order create.
/// </summary>
public record CreateDatedWorkOrdersResult(
    bool Success,
    string Message,
    IReadOnlyList<CreatedDatedWorkOrder> WorkOrders)
{
    /// <summary>A batch that created nothing, and why.</summary>
    public static CreateDatedWorkOrdersResult Failed(string message) => new(false, message, []);

    public static CreateDatedWorkOrdersResult Created(IReadOnlyList<WorkOrder> workOrders) =>
        new(true,
            $"Created {workOrders.Count} work orders.",
            workOrders.Select(workOrder => new CreatedDatedWorkOrder(workOrder.Number!, workOrder.DueDate!.Value)).ToList());
}

/// <summary>
/// Summary of one work order created by <see cref="CreateDatedWorkOrdersCommand"/>.
/// </summary>
public record CreatedDatedWorkOrder(string Number, DateOnly DueDate);
