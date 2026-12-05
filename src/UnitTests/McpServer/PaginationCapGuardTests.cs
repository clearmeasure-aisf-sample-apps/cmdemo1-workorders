using ClearMeasure.Bootcamp.Core.Model;
using ClearMeasure.Bootcamp.Core.Queries;
using ClearMeasure.Bootcamp.McpServer;
using ClearMeasure.Bootcamp.UnitTests.McpServer.Tools;
using ClearMeasure.Bootcamp.UnitTests.TestSupport;
using Shouldly;
using ProductionEmployeeTools = ClearMeasure.Bootcamp.McpServer.Tools.EmployeeTools;
using ProductionWorkOrderTools = ClearMeasure.Bootcamp.McpServer.Tools.WorkOrderTools;

namespace ClearMeasure.Bootcamp.UnitTests.McpServer;

[TestFixture]
public class PaginationCapGuardTests
{
    [TestCase(0, 1)]
    [TestCase(-10, 1)]
    [TestCase(50, 50)]
    [TestCase(int.MaxValue, PaginationCapGuard.CeilingPageSize)]
    public void MaxPageSize_IsClamped_When_GuardBuilt(int configured, int expected)
    {
        new PaginationCapGuard(configured).MaxPageSize.ShouldBe(expected);
    }

    [Test]
    public void Default_CapsAtOneHundred()
    {
        PaginationCapGuard.Default.MaxPageSize.ShouldBe(PaginationCapGuard.DefaultMaxPageSize);
        PaginationCapGuard.DefaultMaxPageSize.ShouldBe(100);
    }

    [Test]
    public void PageSize_AppliesTheCap_When_RequestOmitted()
    {
        new PaginationCapGuard(25).PageSize(null).ShouldBe(25);
    }

    [TestCase(10, 10)]
    [TestCase(26, 25)]
    [TestCase(10_000, 25)]
    [TestCase(0, 1)]
    public void PageSize_ClampsTheRequest_When_Given(int requested, int expected)
    {
        new PaginationCapGuard(25).PageSize(requested).ShouldBe(expected);
    }

    [Test]
    public void Limit_SetsTakeToTheCap_When_QueryHasNone()
    {
        var query = new WorkOrderSpecificationQuery();

        new PaginationCapGuard(25).Limit(query).Take.ShouldBe(25);
    }

    [Test]
    public void Limit_ClampsAnOversizeTake()
    {
        var query = new WorkOrderSpecificationQuery { Take = 500 };

        new PaginationCapGuard(25).Limit(query).ShouldBeSameAs(query);
        query.Take.ShouldBe(25);
    }

    [Test]
    public void Cap_KeepsTheFirstPageInOrder()
    {
        new PaginationCapGuard(3).Cap(Enumerable.Range(1, 10)).ShouldBe([1, 2, 3]);
    }

    [Test]
    public void Cap_ReturnsEverything_When_UnderTheCap()
    {
        new PaginationCapGuard(3).Cap([1, 2]).ShouldBe([1, 2]);
    }

    [Test]
    public async Task ListWorkOrders_SendsAQueryLimitedToTheDefaultCap()
    {
        var bus = new StubToolBus();

        await ProductionWorkOrderTools.ListWorkOrders(bus);

        bus.SentRequests.OfType<WorkOrderSpecificationQuery>().Single().Take
            .ShouldBe(PaginationCapGuard.DefaultMaxPageSize);
    }

    [Test]
    public async Task ListEmployees_ReturnsAtMostTheDefaultCap()
    {
        var bus = new EmployeeListBus(Enumerable.Range(0, PaginationCapGuard.DefaultMaxPageSize + 5)
            .Select(i => EmployeeBuilder.Create($"user{i}").Build())
            .ToArray());

        var json = await ProductionEmployeeTools.ListEmployees(bus);

        System.Text.Json.JsonDocument.Parse(json).RootElement.GetArrayLength()
            .ShouldBe(PaginationCapGuard.DefaultMaxPageSize);
    }

    private sealed class EmployeeListBus(Employee[] employees) : ClearMeasure.Bootcamp.Core.IBus
    {
        public Task<TResponse> Send<TResponse>(MediatR.IRequest<TResponse> request) =>
            Task.FromResult((TResponse)(object)employees);

        public Task<object?> Send(object request) => throw new NotSupportedException();

        public Task Publish(MediatR.INotification notification) => Task.CompletedTask;
    }
}
