using ClearMeasure.Bootcamp.Core;
using ClearMeasure.Bootcamp.Core.Model;
using ClearMeasure.Bootcamp.Core.Queries;
using ClearMeasure.Bootcamp.DataAccess.Handlers;
using ClearMeasure.Bootcamp.DataAccess.Mappings;
using ClearMeasure.Bootcamp.UnitTests.TestSupport;
using Microsoft.Data.Sqlite;
using Shouldly;

namespace ClearMeasure.Bootcamp.UnitTests.Core.Handlers;

[TestFixture]
public class UnassignedCountQueryHandlerTests
{
    private DataContext _context = null!;

    [SetUp]
    public void SetUp()
    {
        var dbPath = Path.Combine(Path.GetTempPath(), $"unassigned_count_test_{Guid.NewGuid():N}.db");
        _context = new DataContext(new FileDbConfig($"Data Source={dbPath}"));
        _context.Database.EnsureCreated();
    }

    [TearDown]
    public async Task TearDown()
    {
        await _context.DisposeAsync();
        SqliteConnection.ClearAllPools();
    }

    [Test]
    public async Task ShouldCountOnlyDraftWorkOrders()
    {
        var creator = EmployeeBuilder.Create("user1").WithFirstName("First").WithLastName("Last").Build();
        _context.Add(creator);
        _context.AddRange(
            WorkOrderBuilder.For(creator, WorkOrderStatus.Draft).WithNumber("UAC-1").Build(),
            WorkOrderBuilder.For(creator, WorkOrderStatus.Draft).WithNumber("UAC-2").Build(),
            WorkOrderBuilder.For(creator, WorkOrderStatus.Assigned).WithNumber("UAC-3").Build(),
            WorkOrderBuilder.For(creator, WorkOrderStatus.InProgress).WithNumber("UAC-4").Build(),
            WorkOrderBuilder.For(creator, WorkOrderStatus.Complete).WithNumber("UAC-5").Build(),
            WorkOrderBuilder.For(creator, WorkOrderStatus.Cancelled).WithNumber("UAC-6").Build());
        await _context.SaveChangesAsync();

        var handler = new UnassignedCountQueryHandler(_context);
        var result = await handler.Handle(new UnassignedCountQuery());

        result.Count.ShouldBe(2);
    }

    [Test]
    public async Task ShouldReturnZero_WhenNoDraftWorkOrders()
    {
        var creator = EmployeeBuilder.Create("user2").WithFirstName("First").WithLastName("Last").Build();
        _context.Add(creator);
        _context.Add(WorkOrderBuilder.For(creator, WorkOrderStatus.Complete).WithNumber("UAC-7").Build());
        await _context.SaveChangesAsync();

        var handler = new UnassignedCountQueryHandler(_context);
        var result = await handler.Handle(new UnassignedCountQuery());

        result.Count.ShouldBe(0);
    }

    private sealed class FileDbConfig(string connectionString) : IDatabaseConfiguration
    {
        public string GetConnectionString() => connectionString;

        public void ResetConnectionPool() { }
    }
}