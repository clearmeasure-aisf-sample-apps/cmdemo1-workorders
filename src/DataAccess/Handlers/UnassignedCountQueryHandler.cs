using ClearMeasure.Bootcamp.Core.Model;
using ClearMeasure.Bootcamp.Core.Queries;
using ClearMeasure.Bootcamp.DataAccess.Mappings;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace ClearMeasure.Bootcamp.DataAccess.Handlers;

/// <summary>
/// Counts work orders awaiting assignment: the Draft status only. Every other status
/// (Assigned, InProgress, Complete, Cancelled) is excluded.
/// </summary>
public class UnassignedCountQueryHandler(DataContext context) :
    IRequestHandler<UnassignedCountQuery, int>
{
    public Task<int> Handle(UnassignedCountQuery request, CancellationToken cancellationToken = default)
    {
        var draft = WorkOrderStatus.Draft;
        return context.Set<WorkOrder>()
            .AsNoTracking()
            .CountAsync(workOrder => workOrder.Status == draft, cancellationToken);
    }
}