using ClearMeasure.Bootcamp.Core.Model;
using ClearMeasure.Bootcamp.Core.Model.StateCommands;
using ClearMeasure.Bootcamp.Core.Services;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace ClearMeasure.Bootcamp.DataAccess.Handlers;

/// <summary>
/// Loads the source work order, saves a new Draft copy of its title, description and room under a newly
/// generated number, and leaves the source untouched.
/// </summary>
public class CloneWorkOrderCommandHandler(
    DbContext dbContext,
    IWorkOrderNumberGenerator numberGenerator,
    TimeProvider time)
    : IRequestHandler<CloneWorkOrderCommand, CloneWorkOrderResult>
{
    public async Task<CloneWorkOrderResult> Handle(CloneWorkOrderCommand request,
        CancellationToken cancellationToken = default)
    {
        var source = await dbContext.Set<WorkOrder>().AsNoTracking()
            .SingleOrDefaultAsync(order => order.Id == request.SourceWorkOrderId, cancellationToken);
        if (source is null)
        {
            return CloneWorkOrderResult.Failed("Work order not found.");
        }

        var creator = await dbContext.Set<Employee>()
            .SingleOrDefaultAsync(employee => employee.Id == request.CreatorId, cancellationToken);
        if (creator is null)
        {
            return CloneWorkOrderResult.Failed("Creator not found.");
        }

        var clone = CloneWorkOrderCommand.CreateClone(
            source, creator, numberGenerator.GenerateNumber(), time.GetUtcNow().DateTime);
        dbContext.Add(clone);
        await dbContext.SaveChangesAsync(cancellationToken);
        return CloneWorkOrderResult.Created(clone);
    }
}
