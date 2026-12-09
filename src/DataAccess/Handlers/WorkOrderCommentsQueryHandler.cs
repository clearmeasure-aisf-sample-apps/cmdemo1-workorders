using ClearMeasure.Bootcamp.Core.Model;
using ClearMeasure.Bootcamp.Core.Queries;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace ClearMeasure.Bootcamp.DataAccess.Handlers;

public class WorkOrderCommentsQueryHandler(DbContext dbContext)
    : IRequestHandler<WorkOrderCommentsQuery, WorkOrderComment[]>
{
    public async Task<WorkOrderComment[]> Handle(WorkOrderCommentsQuery request,
        CancellationToken cancellationToken = default) =>
        await dbContext.Set<WorkOrderComment>()
            .Where(comment => comment.WorkOrderId == request.WorkOrderId)
            .Include(comment => comment.Author)
            .OrderBy(comment => comment.CreatedDate)
            .ToArrayAsync(cancellationToken);
}
