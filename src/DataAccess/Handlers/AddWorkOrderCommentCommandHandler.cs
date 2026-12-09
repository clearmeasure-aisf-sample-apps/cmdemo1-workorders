using ClearMeasure.Bootcamp.Core.Model;
using ClearMeasure.Bootcamp.Core.Model.StateCommands;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace ClearMeasure.Bootcamp.DataAccess.Handlers;

public class AddWorkOrderCommentCommandHandler(DbContext dbContext, TimeProvider time)
    : IRequestHandler<AddWorkOrderCommentCommand, WorkOrderComment>
{
    public async Task<WorkOrderComment> Handle(AddWorkOrderCommentCommand request,
        CancellationToken cancellationToken = default)
    {
        var comment = request.CreateComment(time.GetUtcNow().DateTime);
        dbContext.Add(comment);
        await dbContext.SaveChangesAsync(cancellationToken);
        return comment;
    }
}
