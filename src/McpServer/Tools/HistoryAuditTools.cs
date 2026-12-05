using System.ComponentModel;
using ClearMeasure.Bootcamp.Core;
using ClearMeasure.Bootcamp.Core.Model;
using ClearMeasure.Bootcamp.Core.Queries;
using ModelContextProtocol.Server;

namespace ClearMeasure.Bootcamp.McpServer.Tools;

/// <summary>
/// The status-history audit tool: reports every gap in one work order's persisted status history, proving
/// the audit trail is a complete, unbroken chain from Draft (or None) up to the current status.
/// </summary>
[McpServerToolType]
public class HistoryAuditTools
{
    [McpServerTool(Name = "audit-work-order-history"),
        Description("Audits the persisted status history of one work order by its number and lists every gap: " +
                    "a broken chain, a first entry that does not start from None or Draft, a last entry whose status " +
                    "differs from the current status, an entry with an unchanged status, or an entry with no recorded actor.")]
    public static async Task<string> AuditWorkOrderHistory(
        IBus bus,
        [Description("The work order number")] string workOrderNumber)
    {
        var workOrder = await bus.Send(new WorkOrderByNumberQuery(workOrderNumber));
        return workOrder is null
            ? $"No work order with number '{workOrderNumber}' was found."
            : await AuditHistoryAsync(bus, workOrder);
    }

    private static async Task<string> AuditHistoryAsync(IBus bus, WorkOrder workOrder)
    {
        var history = await bus.Send(new WorkOrderStatusHistoryQuery(workOrder.Id));
        var gaps = StatusHistoryAudit.FindGaps(workOrder.Status, history);
        return gaps.Count == 0
            ? $"The status history of {workOrder.Number} is complete and consistent: no gaps found."
            : string.Join(Environment.NewLine, gaps);
    }
}
