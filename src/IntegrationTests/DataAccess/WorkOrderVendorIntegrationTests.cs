using ClearMeasure.Bootcamp.Core;
using ClearMeasure.Bootcamp.Core.Model;
using ClearMeasure.Bootcamp.Core.Model.StateCommands;
using ClearMeasure.Bootcamp.Core.Queries;
using ClearMeasure.Bootcamp.Core.Services;
using ClearMeasure.Bootcamp.Core.Validation;
using ClearMeasure.Bootcamp.DataAccess.Handlers;
using ClearMeasure.Bootcamp.UnitTests;
using ClearMeasure.Bootcamp.UnitTests.TestSupport;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Shouldly;

namespace ClearMeasure.Bootcamp.IntegrationTests.DataAccess;

/// <summary>
/// The vendor link on work orders: the selected vendor persists while a work order waits, resume and
/// cancel clear it, an inactive or unknown vendor is rejected, and the pending-count query reports one
/// count per vendor including zeros.
/// </summary>
[TestFixture]
internal class WorkOrderVendorIntegrationTests : StatusHistoryAuditSqliteFixture
{
    private StateCommandHandler _handler = null!;
    private Employee _assignee = null!;
    private Vendor _activeVendor = null!;
    private WorkOrder _order = null!;

    [SetUp]
    public async Task SeedOrderAsync()
    {
        _assignee = ObjectMother.Employee("assignee", "Groundskeeper", "Willie");
        _activeVendor = new Vendor { Id = Guid.NewGuid(), Name = "Acme Plumbing", IsActive = true };
        _order = WorkOrderBuilder.Create()
            .WithId(Guid.NewGuid())
            .WithNumber("WO-VENDOR-1")
            .WithTitle("Fix the leak")
            .CreatedBy(_assignee)
            .AssignedTo(_assignee)
            .WithStatus(WorkOrderStatus.Draft)
            .Build();
        Context.AddRange(_assignee, _activeVendor, _order);
        await Context.SaveChangesAsync();
        _handler = new StateCommandHandler(Context, TimeProvider.System, new NoOpDistributedBus(),
            NullLogger<StateCommandHandler>.Instance);
    }

    [Test]
    public async Task WaitOnVendor_PersistsTheSelectedVendor()
    {
        await MoveToWaitingAsync(_activeVendor.Id);

        _order.VendorId.ShouldBe(_activeVendor.Id);
        _order.Vendor!.Id.ShouldBe(_activeVendor.Id);

        Context.ChangeTracker.Clear();
        var reloaded = await Context.Set<WorkOrder>().SingleAsync(order => order.Id == _order.Id);
        reloaded.VendorId.ShouldBe(_activeVendor.Id);
        reloaded.Vendor!.Name.ShouldBe("Acme Plumbing");
        reloaded.IsWaitingOnVendor.ShouldBeTrue();
    }

    [Test]
    public async Task WaitOnVendor_WithoutAVendor_LeavesTheLinkEmpty()
    {
        await MoveToWaitingAsync(null);

        _order.VendorId.ShouldBeNull();
        _order.Vendor.ShouldBeNull();
        _order.IsWaitingOnVendor.ShouldBeTrue();
    }

    [Test]
    public async Task Resume_ClearsTheVendorLink()
    {
        await MoveToWaitingAsync(_activeVendor.Id);

        var result = await _handler.Handle(
            new WaitingOnVendorToInProgressCommand(_order, _assignee), CancellationToken.None);

        result.WorkOrder.VendorId.ShouldBeNull();
        result.WorkOrder.WaitingOnVendorSince.ShouldBeNull();
        result.WorkOrder.Status.ShouldBe(WorkOrderStatus.InProgress);
    }

    [Test]
    public async Task Cancel_ClearsTheVendorLink()
    {
        await MoveToWaitingAsync(_activeVendor.Id);

        var result = await _handler.Handle(
            new WaitingOnVendorToCancelledCommand(_order, _assignee), CancellationToken.None);

        result.WorkOrder.VendorId.ShouldBeNull();
        result.WorkOrder.Status.ShouldBe(WorkOrderStatus.Cancelled);
    }

    [Test]
    public async Task InactiveVendor_ClearsTheLinkInsteadOfPersistingIt()
    {
        var inactiveVendor = new Vendor { Id = Guid.NewGuid(), Name = "Closed for Business", IsActive = false };
        Context.Add(inactiveVendor);
        await Context.SaveChangesAsync();

        await MoveToWaitingAsync(inactiveVendor.Id);

        _order.VendorId.ShouldBeNull();
        _order.Vendor.ShouldBeNull();
        _order.IsWaitingOnVendor.ShouldBeTrue();
    }

    [Test]
    public async Task UnknownVendor_IsRejectedByTheForeignKey()
    {
        var orphan = WorkOrderBuilder.Create()
            .WithNumber("WO-VENDOR-ORPHAN")
            .WithStatus(WorkOrderStatus.Draft)
            .WithVendorId(Guid.NewGuid())
            .Build();
        Context.Add(orphan);

        await Should.ThrowAsync<DbUpdateException>(() => Context.SaveChangesAsync());
    }

    [Test]
    public async Task PendingWorkOrderCount_ReportsOneCountPerVendor_IncludingZeros()
    {
        var idleVendor = new Vendor { Id = Guid.NewGuid(), Name = "Idle Co", IsActive = true };
        Context.Add(idleVendor);
        await Context.SaveChangesAsync();
        await MoveToWaitingAsync(_activeVendor.Id);

        var handler = new VendorQueryHandler(Context,
            new CreateVendorCommandShapeRules(new CreateVendorCommandValidator()));
        var counts = await handler.Handle(new VendorPendingWorkOrderCountQuery(), CancellationToken.None);

        counts.Single(entry => entry.VendorId == _activeVendor.Id).WaitingWorkOrderCount.ShouldBe(1);
        counts.Single(entry => entry.VendorId == idleVendor.Id).WaitingWorkOrderCount.ShouldBe(0);
        counts.Length.ShouldBe(2);
    }

    private async Task MoveToWaitingAsync(Guid? vendorId)
    {
        await _handler.Handle(new DraftToAssignedCommand(_order, _assignee), CancellationToken.None);
        await _handler.Handle(new AssignedToInProgressCommand(_order, _assignee), CancellationToken.None);
        var result = await _handler.Handle(
            new InProgressToWaitingOnVendorCommand(_order, _assignee) { VendorId = vendorId }, CancellationToken.None);
        _order = result.WorkOrder;
    }

    private sealed class NoOpDistributedBus : IDistributedBus
    {
        public Task PublishAsync<TEvent>(TEvent? @event, CancellationToken cancellationToken = default) =>
            Task.CompletedTask;
    }
}