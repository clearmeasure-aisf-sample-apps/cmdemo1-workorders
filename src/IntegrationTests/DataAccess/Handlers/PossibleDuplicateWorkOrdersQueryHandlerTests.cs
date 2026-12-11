using ClearMeasure.Bootcamp.Core;
using ClearMeasure.Bootcamp.Core.Model;
using ClearMeasure.Bootcamp.Core.Queries;
using ClearMeasure.Bootcamp.Core.Services;
using ClearMeasure.Bootcamp.DataAccess.Handlers;
using ClearMeasure.Bootcamp.IntegrationTests.TestSupport;
using ClearMeasure.Bootcamp.UnitTests.TestSupport;
using Shouldly;

namespace ClearMeasure.Bootcamp.IntegrationTests.DataAccess.Handlers;

/// <summary>
/// Persistence-level coverage for <see cref="PossibleDuplicateWorkOrdersQueryHandler"/>: the
/// matching and non-matching cases against real persisted rows.
/// </summary>
[TestFixture]
public class PossibleDuplicateWorkOrdersQueryHandlerTests
{
    [Test]
    public async Task ShouldReturnOpenWorkOrdersMatchingTheTitleRegardlessOfCase()
    {
        var creator = GivenCreator("pdwo-match");
        var context = await GivenOrdersAsync(creator);
        var handler = new PossibleDuplicateWorkOrdersQueryHandler(context);

        var result = await handler.Handle(
            new PossibleDuplicateWorkOrdersQuery("  replace ORGAN bulbs ", null, Guid.Empty));

        result.Single().Number.ShouldBe("WO-M1");
        result.Single().Status.ShouldBe(WorkOrderStatus.Assigned);
    }

    [Test]
    public async Task ShouldReturnNothing_WhenOnlyClosedOrDifferentTitlesExist()
    {
        var creator = GivenCreator("pdwo-nomatch");
        var context = await GivenOrdersAsync(creator, includeOpenMatch: false);
        var handler = new PossibleDuplicateWorkOrdersQueryHandler(context);

        (await handler.Handle(new PossibleDuplicateWorkOrdersQuery("Replace organ bulbs", null, Guid.Empty)))
            .ShouldBeEmpty();
    }

    private static Employee GivenCreator(string userName) =>
        EmployeeBuilder.Create(userName)
            .WithFirstName("Possible").WithLastName("Duplicate").WithEmail(TestData.Email(userName)).Build();

    private static readonly string[] TestNumbers = ["WO-M1", "WO-C1", "WO-O1"];

    private static async Task<CountingDataContext> GivenOrdersAsync(Employee creator, bool includeOpenMatch = true)
    {
        var context = new CountingDataContext(TestHost.GetRequiredService<IDatabaseConfiguration>());
        await ClearSeededRowsAsync(context, creator, TestNumbers);
        context.Add(creator);
        var orders = new List<WorkOrder>
        {
            OpenOrder(creator, "WO-C1", "Replace organ bulbs", WorkOrderStatus.Complete),
            OpenOrder(creator, "WO-O1", "Fix the leaking sink", WorkOrderStatus.Draft)
        };
        if (includeOpenMatch)
        {
            orders.Add(OpenOrder(creator, "WO-M1", "Replace organ bulbs", WorkOrderStatus.Assigned));
        }

        context.AddRange(orders);
        await context.SaveChangesAsync();
        return context;
    }

    /// <summary>Removes rows a previous run of these tests left in the persistent LocalDb.</summary>
    private static async Task ClearSeededRowsAsync(CountingDataContext context, Employee creator, string[] numbers)
    {
        var staleOrders = context.Set<WorkOrder>()
            .Where(order => numbers.Contains(order.Number))
            .ToArray();
        if (staleOrders.Length > 0)
        {
            context.RemoveRange(staleOrders);
        }

        var staleEmployees = context.Set<Employee>()
            .Where(employee => employee.UserName == creator.UserName)
            .ToArray();
        if (staleEmployees.Length > 0)
        {
            context.RemoveRange(staleEmployees);
        }

        await context.SaveChangesAsync();
    }

    private static WorkOrder OpenOrder(Employee creator, string number, string title, WorkOrderStatus status)
    {
        var order = WorkOrderBuilder.For(creator, status)
            .WithNumber(number)
            .WithTitle(title)
            .Build();
        order.CreatedDate = new DateTime(2026, 1, 1, 8, 0, 0, DateTimeKind.Utc);
        return order;
    }
}