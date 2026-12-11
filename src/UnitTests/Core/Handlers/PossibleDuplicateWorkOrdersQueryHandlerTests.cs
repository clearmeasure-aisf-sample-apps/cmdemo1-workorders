using ClearMeasure.Bootcamp.Core;
using ClearMeasure.Bootcamp.Core.Model;
using ClearMeasure.Bootcamp.Core.Queries;
using ClearMeasure.Bootcamp.DataAccess.Handlers;
using ClearMeasure.Bootcamp.DataAccess.Mappings;
using ClearMeasure.Bootcamp.UnitTests.TestSupport;
using Microsoft.Data.Sqlite;
using Shouldly;

namespace ClearMeasure.Bootcamp.UnitTests.Core.Handlers;

/// <summary>
/// Matching-rule tests for <see cref="PossibleDuplicateWorkOrdersQueryHandler"/>: case-insensitive
/// title match, room narrowing, exclusion, closed-status filtering, cap and ordering.
/// </summary>
[TestFixture]
public class PossibleDuplicateWorkOrdersQueryHandlerTests
{
    private const string Title = "Replace organ bulbs";

    private DataContext _context = null!;
    private Employee _creator = null!;
    private PossibleDuplicateWorkOrdersQueryHandler _handler = null!;

    [SetUp]
    public void SetUp()
    {
        var dbPath = Path.Combine(Path.GetTempPath(), $"pdwo_test_{Guid.NewGuid():N}.db");
        _context = new DataContext(new FileDbConfig($"Data Source={dbPath}"));
        _context.Database.EnsureCreated();
        _creator = new Employee("creator", "Test", "Creator", "creator@test.com");
        _context.Add(_creator);
        _handler = new PossibleDuplicateWorkOrdersQueryHandler(_context);
    }

    [TearDown]
    public async Task TearDown()
    {
        await _context.DisposeAsync();
        SqliteConnection.ClearAllPools();
    }

    [Test]
    public async Task ShouldMatchTitleCaseInsensitivelyAndIgnoreSurroundingWhitespace()
    {
        AddOrder("WO-1", "  replace ORGAN bulbs  ", WorkOrderStatus.Draft);
        await _context.SaveChangesAsync();

        var result = await _handler.Handle(new PossibleDuplicateWorkOrdersQuery(Title, null, Guid.Empty));

        result.Single().Number.ShouldBe("WO-1");
    }

    [Test]
    public async Task ShouldNarrowByRoomNumberCaseInsensitively_WhenRoomSupplied()
    {
        AddOrder("WO-1", Title, WorkOrderStatus.Draft, "Sanctuary");
        AddOrder("WO-2", Title, WorkOrderStatus.Draft, "sANctuary");
        AddOrder("WO-3", Title, WorkOrderStatus.Draft, "Foyer");
        AddOrder("WO-4", Title, WorkOrderStatus.Draft, null);
        await _context.SaveChangesAsync();

        var result = await _handler.Handle(new PossibleDuplicateWorkOrdersQuery(Title, "  SANCTUARY  ", Guid.Empty));

        result.Select(order => order.Number).ShouldBe(["WO-1", "WO-2"], ignoreOrder: true);
    }

    [Test]
    public async Task ShouldNotNarrow_WhenRoomIsBlank()
    {
        AddOrder("WO-1", Title, WorkOrderStatus.Draft, "Sanctuary");
        AddOrder("WO-2", Title, WorkOrderStatus.Draft, null);
        await _context.SaveChangesAsync();

        var result = await _handler.Handle(new PossibleDuplicateWorkOrdersQuery(Title, "   ", Guid.Empty));

        result.Select(order => order.Number).ShouldBe(["WO-1", "WO-2"], ignoreOrder: true);
    }

    [Test]
    public async Task ShouldExcludeTheWorkOrderBeingEdited()
    {
        var editing = AddOrder("WO-1", Title, WorkOrderStatus.Draft);
        AddOrder("WO-2", Title, WorkOrderStatus.Draft);
        await _context.SaveChangesAsync();

        var result = await _handler.Handle(new PossibleDuplicateWorkOrdersQuery(Title, null, editing.Id));

        result.Single().Number.ShouldBe("WO-2");
    }

    [Test]
    public async Task ShouldExcludeClosedWorkOrders()
    {
        AddOrder("WO-DRAFT", Title, WorkOrderStatus.Draft);
        AddOrder("WO-ASSIGNED", Title, WorkOrderStatus.Assigned);
        AddOrder("WO-PROGRESS", Title, WorkOrderStatus.InProgress);
        AddOrder("WO-COMPLETE", Title, WorkOrderStatus.Complete);
        AddOrder("WO-CANCELLED", Title, WorkOrderStatus.Cancelled);
        await _context.SaveChangesAsync();

        var result = await _handler.Handle(new PossibleDuplicateWorkOrdersQuery(Title, null, Guid.Empty));

        result.Select(order => order.Number)
            .ShouldBe(["WO-DRAFT", "WO-ASSIGNED", "WO-PROGRESS"], ignoreOrder: true);
    }

    [Test]
    public async Task ShouldCapAtMaxResultsAndReturnNewestFirst()
    {
        for (var index = 1; index <= PossibleDuplicateWorkOrdersQuery.MaxResults + 2; index++)
        {
            var order = AddOrder($"WO-{index:00}", Title, WorkOrderStatus.Draft);
            order.CreatedDate = new DateTime(2026, 1, index, 8, 0, 0, DateTimeKind.Utc);
        }

        await _context.SaveChangesAsync();

        var result = await _handler.Handle(new PossibleDuplicateWorkOrdersQuery(Title, null, Guid.Empty));

        result.Length.ShouldBe(PossibleDuplicateWorkOrdersQuery.MaxResults);
        result.Select(order => order.Number).ShouldBe(
            ["WO-07", "WO-06", "WO-05", "WO-04", "WO-03"]);
    }

    [Test]
    public async Task ShouldReturnEmpty_WhenTitleIsBlank()
    {
        AddOrder("WO-1", Title, WorkOrderStatus.Draft);
        await _context.SaveChangesAsync();

        (await _handler.Handle(new PossibleDuplicateWorkOrdersQuery("   ", null, Guid.Empty))).ShouldBeEmpty();
        (await _handler.Handle(new PossibleDuplicateWorkOrdersQuery(string.Empty, null, Guid.Empty))).ShouldBeEmpty();
    }

    [Test]
    public async Task ShouldReturnEmpty_WhenNoTitleMatches()
    {
        AddOrder("WO-1", "Fix the leaking sink", WorkOrderStatus.Draft);
        await _context.SaveChangesAsync();

        (await _handler.Handle(new PossibleDuplicateWorkOrdersQuery(Title, null, Guid.Empty))).ShouldBeEmpty();
    }

    private WorkOrder AddOrder(string number, string title, WorkOrderStatus status, string? roomNumber = null)
    {
        var order = WorkOrderBuilder.Create()
            .WithId(Guid.NewGuid())
            .WithNumber(number)
            .WithTitle(title)
            .InRoom(roomNumber)
            .WithStatus(status)
            .CreatedBy(_creator)
            .Build();
        order.CreatedDate ??= new DateTime(2026, 1, 1, 8, 0, 0, DateTimeKind.Utc);
        _context.Add(order);
        return order;
    }

    private sealed class FileDbConfig(string connectionString) : IDatabaseConfiguration
    {
        public string GetConnectionString() => connectionString;

        public void ResetConnectionPool() { }
    }
}