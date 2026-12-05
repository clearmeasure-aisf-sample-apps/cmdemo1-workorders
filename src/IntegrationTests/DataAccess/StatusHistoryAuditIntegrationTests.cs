using ClearMeasure.Bootcamp.Core;
using ClearMeasure.Bootcamp.Core.Model;
using ClearMeasure.Bootcamp.Core.Model.StateCommands;
using ClearMeasure.Bootcamp.Core.Queries;
using ClearMeasure.Bootcamp.Core.Services;
using ClearMeasure.Bootcamp.DataAccess.Handlers;
using ClearMeasure.Bootcamp.DataAccess.Mappings;
using ClearMeasure.Bootcamp.UnitTests;
using ClearMeasure.Bootcamp.UnitTests.TestSupport;
using MediatR;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Shouldly;

namespace ClearMeasure.Bootcamp.IntegrationTests.DataAccess;

/// <summary>
/// One throwaway SQLite file per test: the audit integration tests need a real DbContext but no full host.
/// </summary>
internal abstract class StatusHistoryAuditSqliteFixture
{
    private string DbPath { get; set; } = null!;
    protected DataContext Context { get; private set; } = null!;

    [SetUp]
    public async Task CreateDatabaseAsync()
    {
        DbPath = Path.Combine(Path.GetTempPath(), Guid.NewGuid() + ".db");
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                { "ConnectionStrings:SqlConnectionString", $"Data Source={DbPath}" }
            })
            .Build();

        Context = new DataContext(new TestDatabaseConfiguration(configuration));
        await Context.Database.EnsureCreatedAsync();
    }

    [TearDown]
    public void DisposeDatabase()
    {
        Context.Dispose();
        SqliteConnection.ClearAllPools();
        if (File.Exists(DbPath))
        {
            File.Delete(DbPath);
        }
    }
}

[TestFixture]
internal class StatusHistoryAuditIntegrationTests : StatusHistoryAuditSqliteFixture
{
    private StateCommandHandler? _handler;
    private WorkOrder? _order;
    private Employee? _assignee;

    [SetUp]
    public async Task SeedDraftOrderAsync()
    {
        // The assignee drafts and assigns the order to themselves: Assign is the creator's command, and every
        // later move is the assignee's, so one actor runs the whole lifecycle.
        _assignee = ObjectMother.Employee("assignee", "Groundskeeper", "Willie");
        _order = WorkOrderBuilder.Create()
            .WithId(Guid.NewGuid())
            .WithTitle("Audited order")
            .WithDescription("Full lifecycle")
            .CreatedBy(_assignee)
            .AssignedTo(_assignee)
            .WithStatus(WorkOrderStatus.Draft)
            .CreatedAt(new DateTime(2025, 1, 1, 8, 0, 0, DateTimeKind.Utc))
            .Build();
        Context.AddRange(_assignee, _order);
        await Context.SaveChangesAsync();

        _handler = new StateCommandHandler(Context, TimeProvider.System, new NoOpDistributedBus(),
            NullLogger<StateCommandHandler>.Instance);
    }

    [Test]
    public async Task FullLifecycle_HistoryIsCompleteAndConsistent()
    {
        await ExecuteLifecycleAsync();

        var history = await new WorkOrderStatusHistoryQueryHandler(Context)
            .Handle(new WorkOrderStatusHistoryQuery(_order!.Id), CancellationToken.None);

        // Five actual status moves: Draft->Assigned, Assigned->InProgress, InProgress->Assigned (shelve),
        // Assigned->InProgress, InProgress->Complete. Waiting on a vendor is a sub-state of InProgress and
        // writes no history row.
        history.Length.ShouldBe(5);
        StatusHistoryAudit.FindGaps(WorkOrderStatus.Complete, history).ShouldBeEmpty();
        history.ShouldAllBe(row => row.ChangedBy != null && row.ChangedBy.UserName == "assignee");
        var shelveRow = history.Single(row => row.FromStatus == WorkOrderStatus.InProgress
                                             && row.ToStatus == WorkOrderStatus.Assigned);
        shelveRow.Reason.ShouldBe("Waiting on parts");
    }

    [Test]
    public async Task BrokenChainHistory_WhenReloadedThroughQueryHandler_FindsGaps()
    {
        var auditor = ObjectMother.Employee("auditor");
        var order = WorkOrderBuilder.Create()
            .WithId(Guid.NewGuid())
            .WithTitle("Broken chain order")
            .CreatedBy(auditor)
            .WithStatus(WorkOrderStatus.Complete)
            .Build();
        var firstRow = ObjectMother.StatusChangeFor(order, WorkOrderStatus.Draft, WorkOrderStatus.Assigned,
            new DateTime(2025, 2, 1, 10, 0, 0, DateTimeKind.Utc));
        var secondRow = ObjectMother.StatusChangeFor(order, WorkOrderStatus.InProgress, WorkOrderStatus.Complete,
            new DateTime(2025, 2, 3, 10, 0, 0, DateTimeKind.Utc));
        Context.AddRange(auditor, order, firstRow, secondRow);
        await Context.SaveChangesAsync();

        var history = await new WorkOrderStatusHistoryQueryHandler(Context)
            .Handle(new WorkOrderStatusHistoryQuery(order.Id), CancellationToken.None);
        var gaps = StatusHistoryAudit.FindGaps(order.Status, history);

        gaps.ShouldContain(gap => gap.Contains("History chain is broken"));
        gaps.ShouldContain(gap => gap.Contains("starts from In Progress but the previous entry ended at Assigned"));
    }

    private async Task ExecuteLifecycleAsync()
    {
        var order = _order!;
        var actor = _assignee!;
        await SendAsync(new DraftToAssignedCommand(order, actor));
        await SendAsync(new AssignedToInProgressCommand(order, actor));
        await SendAsync(new InProgressToWaitingOnVendorCommand(order, actor));
        await SendAsync(new WaitingOnVendorToInProgressCommand(order, actor));
        await SendAsync(new InProgressToAssignedCommand(order, actor) { Reason = "  Waiting on parts  " });
        await SendAsync(new AssignedToInProgressCommand(order, actor));
        await SendAsync(new InProgressToCompleteCommand(order, actor));
    }

    private async Task SendAsync(StateCommandBase command)
    {
        var result = await _handler!.Handle(command, CancellationToken.None);
        _order = result.WorkOrder;
    }

    private sealed class NoOpDistributedBus : IDistributedBus
    {
        public Task PublishAsync<TEvent>(TEvent? @event, CancellationToken cancellationToken = default) =>
            Task.CompletedTask;
    }
}

[TestFixture]
internal class DatedWorkOrderCreationHistoryTests : StatusHistoryAuditSqliteFixture
{
    private Employee? _creator;

    [SetUp]
    public async Task SeedEmployeesAsync()
    {
        _creator = ObjectMother.Employee("tl");
        Context.AddRange(_creator, ObjectMother.Employee("gw", "Groundskeeper", "Willie"));
        await Context.SaveChangesAsync();
    }

    [Test]
    public async Task CreateAsync_WritesNoneToAssignedHistoryRow_ForEveryCreatedOrder()
    {
        var creator = new DatedWorkOrderBatchCreator(Context, new NoOpBus(), new UniqueNumbers(), TimeProvider.System);
        var result = await creator.CreateAsync(
            new CreateDatedWorkOrdersCommand("tl", "gw", "Mow the grass", "Weekly Saturday mow",
                [new DateOnly(2026, 8, 29), new DateOnly(2026, 9, 5)]),
            NullLogger.Instance,
            CancellationToken.None);

        result.Success.ShouldBeTrue();
        var orders = await Context.Set<WorkOrder>().AsNoTracking().ToListAsync();
        var rows = await Context.Set<WorkOrderStatusChange>().AsNoTracking().ToListAsync();
        orders.Count.ShouldBe(2);
        rows.Count.ShouldBe(2);
        var creatorId = _creator!.Id;
        rows.ShouldAllBe(row => row.FromStatus == WorkOrderStatus.None
                                && row.ToStatus == WorkOrderStatus.Assigned
                                && row.ChangedById == creatorId);
        orders.ShouldAllBe(order => rows.Any(row => row.WorkOrderId == order.Id));
        orders.ShouldAllBe(order => StatusHistoryAudit.FindGaps(
            WorkOrderStatus.Assigned, rows.Where(row => row.WorkOrderId == order.Id)).Count == 0);
    }

    private sealed class NoOpBus : IBus
    {
        public Task<TResponse> Send<TResponse>(IRequest<TResponse> request) =>
            throw new NotSupportedException();

        public Task<object?> Send(object request) =>
            throw new NotSupportedException();

        public Task Publish(INotification notification) => Task.CompletedTask;
    }

    private sealed class UniqueNumbers : IWorkOrderNumberGenerator
    {
        public string GenerateNumber() => "WO" + Guid.NewGuid().ToString("N")[..6].ToUpperInvariant();
    }
}
