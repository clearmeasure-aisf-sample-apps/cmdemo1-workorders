using ClearMeasure.Bootcamp.Core;
using ClearMeasure.Bootcamp.Core.Model;
using ClearMeasure.Bootcamp.Core.Model.StateCommands;
using ClearMeasure.Bootcamp.Core.Services;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace ClearMeasure.Bootcamp.DataAccess.Handlers;

/// <summary>
/// Persists work-order state commands. Existing rows are loaded and updated in place so
/// EF compares against database originals. Clear+Attach+Update left shadow FKs such as
/// AssigneeId unmodified when Cancel nulled the navigation on a detached graph (#9118).
/// </summary>
public class StateCommandHandler(
    DbContext dbContext,
    TimeProvider time,
    IDistributedBus distributedBus,
    ILogger<StateCommandHandler> logger)
    : IRequestHandler<StateCommandBase, StateCommandResult>
{
    public async Task<StateCommandResult> Handle(StateCommandBase request,
        CancellationToken cancellationToken = default)
    {
        logger.LogInformation("Executing");
        var currentDateTime = time.GetUtcNow().DateTime;
        var beginStatus = request.GetBeginStatus();
        request.Execute(new StateCommandContext { CurrentDateTime = currentDateTime });

        var order = request.WorkOrder;
        if (order.Assignee == order.Creator)
        {
            order.Assignee = order.Creator; //EFCore reference checking
        }

        var transition = WorkOrderStatusTransition.Of(request, beginStatus, currentDateTime);
        var persisted = await PersistAsync(order, transition, cancellationToken);

        var loweredTransitionVerb = request.TransitionVerbPastTense.ToLowerInvariant();
        var workOrderNumber = persisted.Number;
        var fullName = request.CurrentUser.GetFullName();

        var debugMessage = $"{fullName} has {loweredTransitionVerb} work order {workOrderNumber}";
        logger.LogDebug(debugMessage);
        logger.LogInformation("Executed");

        var result = new StateCommandResult(persisted, request.TransitionVerbPresentTense, debugMessage);

        await distributedBus.PublishAsync(request.StateTransitionEvent, cancellationToken);
        return result;
    }

    private async Task<WorkOrder> PersistAsync(
        WorkOrder order,
        WorkOrderStatusTransition transition,
        CancellationToken cancellationToken)
    {
        dbContext.ChangeTracker.Clear();
        var persisted = order.Id == Guid.Empty
            ? await InsertNewAsync(order, cancellationToken)
            : await UpdateExistingAsync(order, cancellationToken);

        // Recorded in the same SaveChanges (one transaction) as the work order.
        if (transition.ChangeOf(persisted) is { } statusChange)
        {
            dbContext.Add(statusChange);
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        return persisted;
    }

    private async Task<WorkOrder> InsertNewAsync(WorkOrder order, CancellationToken cancellationToken)
    {
        if (await dbContext.Set<WorkOrder>().AnyAsync(w => w.Number == order.Number, cancellationToken))
        {
            throw new InvalidOperationException($"Work order number {order.Number} already exists.");
        }

        dbContext.Attach(order);
        dbContext.Add(order);
        return order;
    }

    private async Task<WorkOrder> UpdateExistingAsync(WorkOrder order, CancellationToken cancellationToken)
    {
        var existing = await dbContext.Set<WorkOrder>()
            .SingleAsync(workOrder => workOrder.Id == order.Id, cancellationToken);

        dbContext.Entry(existing).CurrentValues.SetValues(order);
        // Attachments remain database-owned; remoted commands do not carry a complete collection.
        await ApplyRelationshipsAsync(existing, order, cancellationToken);
        return existing;
    }

    private async Task ApplyRelationshipsAsync(
        WorkOrder target,
        WorkOrder source,
        CancellationToken cancellationToken)
    {
        if (source.Creator != null)
        {
            target.Creator = await ResolveEmployeeAsync(source.Creator.Id, cancellationToken);
        }

        target.Assignee = source.Assignee == null
            ? null
            : await ResolveEmployeeAsync(source.Assignee.Id, cancellationToken);

        var vendor = await ResolveVendorAsync(source.VendorId, cancellationToken);
        target.VendorId = vendor?.Id;
        target.Vendor = vendor;
    }

    /// <summary>
    /// Resolves the waiting-on-vendor link. A vendor that no longer exists or is inactive clears the
    /// link rather than pointing the work order at an invalid vendor.
    /// </summary>
    private async Task<Vendor?> ResolveVendorAsync(Guid? vendorId, CancellationToken cancellationToken)
    {
        if (vendorId == null)
        {
            return null;
        }

        var vendor = await dbContext.Set<Vendor>()
            .SingleOrDefaultAsync(v => v.Id == vendorId, cancellationToken);
        return vendor is { IsActive: true } ? vendor : null;
    }

    private async Task<Employee> ResolveEmployeeAsync(Guid employeeId, CancellationToken cancellationToken)
    {
        var tracked = dbContext.Set<Employee>().Local
            .FirstOrDefault(employee => employee.Id == employeeId);
        if (tracked != null)
        {
            return tracked;
        }

        return await dbContext.Set<Employee>()
            .SingleAsync(employee => employee.Id == employeeId, cancellationToken);
    }
}
