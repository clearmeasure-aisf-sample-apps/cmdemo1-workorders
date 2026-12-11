using ClearMeasure.Bootcamp.Core.Model;
using ClearMeasure.Bootcamp.Core.Queries;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace ClearMeasure.Bootcamp.DataAccess.Handlers;

/// <summary>
/// Advisory possible-duplicate lookup for the work-order manage page: open work orders whose
/// title matches the input title (trim + case-insensitive), optionally narrowed by room.
/// </summary>
public class PossibleDuplicateWorkOrdersQueryHandler(DbContext dbContext) :
    IRequestHandler<PossibleDuplicateWorkOrdersQuery, WorkOrder[]>
{
    public async Task<WorkOrder[]> Handle(PossibleDuplicateWorkOrdersQuery query,
        CancellationToken cancellationToken = default)
    {
        var title = query.Title?.Trim();
        if (string.IsNullOrEmpty(title))
        {
            return [];
        }

        var room = query.RoomNumber?.Trim();
        var openWorkOrders = await dbContext.Set<WorkOrder>()
            .AsNoTracking()
            .Where(WorkOrderSpecifications.Open)
            .ToArrayAsync(cancellationToken);

        return openWorkOrders
            .Where(workOrder => workOrder.Id != query.ExcludeId)
            .Where(workOrder => Matches(workOrder.Title, title))
            .Where(workOrder => string.IsNullOrEmpty(room) || Matches(workOrder.RoomNumber, room))
            .OrderByDescending(workOrder => workOrder.CreatedDate)
            .Take(PossibleDuplicateWorkOrdersQuery.MaxResults)
            .ToArray();
    }

    private static bool Matches(string? value, string expected) =>
        string.Equals(value?.Trim(), expected, StringComparison.OrdinalIgnoreCase);
}