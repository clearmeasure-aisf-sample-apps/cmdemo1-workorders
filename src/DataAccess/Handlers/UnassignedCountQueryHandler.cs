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
    IRequestHandler<UnassignedCountQuery, UnassignedCountResponse>
{
    public async Task<UnassignedCountResponse> Handle(UnassignedCountQuery request, CancellationToken cancellationToken = default)
    {
        var draft = WorkOrderStatus.Draft;
        var count = await context.Set<WorkOrder>()
            .AsNoTracking()
            .CountAsync(workOrder => workOrder.Status == draft, cancellationToken);
        return new UnassignedCountResponse(count);
    }
}