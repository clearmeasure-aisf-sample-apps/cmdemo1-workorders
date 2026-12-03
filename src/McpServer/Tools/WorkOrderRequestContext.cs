using ClearMeasure.Bootcamp.Core;
using ClearMeasure.Bootcamp.Core.Model;
using ClearMeasure.Bootcamp.Core.Model.FieldRules;
using ClearMeasure.Bootcamp.Core.Queries;

namespace ClearMeasure.Bootcamp.McpServer.Tools;

/// <summary>
/// The work order an MCP tool acts on and the employee executing the request, loaded by number and username.
/// </summary>
internal sealed record WorkOrderRequestContext(WorkOrder WorkOrder, Employee ExecutingUser)
{
    /// <summary>
    /// The result of loading a work order and its executing user: either the loaded context (with no error) or an error message (with no context).
    /// </summary>
    internal sealed record WorkOrderRequestResult(WorkOrderRequestContext? Context, string? Error);

    /// <summary>Loads the work order by number and the executing user by username, or returns the error message.</summary>
    public static async Task<WorkOrderRequestResult> LoadAsync(
        IBus bus,
        string workOrderNumber,
        string executingUsername)
    {
        if (string.IsNullOrWhiteSpace(workOrderNumber))
        {
            return new WorkOrderRequestResult(null, NotFound(workOrderNumber));
        }

        var workOrder = await bus.Send(new WorkOrderByNumberQuery(workOrderNumber));
        if (workOrder == null)
        {
            return new WorkOrderRequestResult(null, NotFound(workOrderNumber));
        }

        var executingUser = await EmployeeLookup.FindAsync(bus, executingUsername);
        return executingUser == null
            ? new WorkOrderRequestResult(null, $"Employee with username '{executingUsername}' not found.")
            : new WorkOrderRequestResult(new WorkOrderRequestContext(workOrder, executingUser), null);
    }

    /// <summary>As <see cref="LoadAsync"/>, for the edit tools, which require a work-order number.</summary>
    public static Task<WorkOrderRequestResult> LoadForEditAsync(
        IBus bus,
        string workOrderNumber,
        string executingUsername) =>
        string.IsNullOrWhiteSpace(workOrderNumber)
            ? Task.FromResult(new WorkOrderRequestResult(null, WorkOrderFieldMessages.WorkOrderNumberRequired))
            : LoadAsync(bus, workOrderNumber, executingUsername);

    private static string NotFound(string workOrderNumber) =>
        $"No work order found with number '{workOrderNumber}'.";
}
