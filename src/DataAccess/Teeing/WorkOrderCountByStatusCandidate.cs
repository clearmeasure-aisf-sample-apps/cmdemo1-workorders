using ClearMeasure.Bootcamp.Core.Model;
using ClearMeasure.Bootcamp.DataAccess.Mappings;
using Microsoft.EntityFrameworkCore;

namespace ClearMeasure.Bootcamp.DataAccess.Teeing;

/// <summary>
/// Scientist (candidate) implementation of the WorkOrderCountByStatus read: loads only the status
/// column and counts in memory, deliberately a different query shape than the SQL GroupBy control.
/// Results are compared against the control by <see cref="StatusCountsTeeBehavior"/> and never
/// returned to callers.
/// </summary>
public sealed class WorkOrderCountByStatusCandidate(DataContext context)
{
    /// <summary>Counts work orders per status key, zero for statuses with no rows.</summary>
    public async Task<Dictionary<string, int>> CountAsync(CancellationToken cancellationToken)
    {
        var statuses = await context.Set<WorkOrder>()
            .AsNoTracking()
            .Select(workOrder => workOrder.Status)
            .ToListAsync(cancellationToken);

        return WorkOrderStatus.GetAllItems().ToDictionary(status => status.Key, status => statuses.Count(s => s == status));
    }
}
