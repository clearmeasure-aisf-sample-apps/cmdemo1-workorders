using ClearMeasure.Bootcamp.Core.Model;
using ClearMeasure.Bootcamp.Core.Queries;
using Shouldly;

namespace ClearMeasure.Bootcamp.IntegrationTests.DataAccess.WorkOrderSpecification;

[TestFixture]
public class UnassignedFilterTests
{
    [Test]
    public async Task ShouldReturnOnlyUnassignedOrders_WhenUnassignedOnly()
    {
        var (employee, numbers) = await WorkOrderSpecificationSteps.SeedUnassignedOrdersAsync();

        var specification = new WorkOrderSpecificationQuery();
        specification.MatchUnassignedOnly(true);
        specification.MatchCreator(employee);
        var orders = await WorkOrderQuerySteps.SearchAsync(specification);

        orders.Select(o => o.Number).ShouldBe([numbers[1], numbers[2], numbers[3]], ignoreOrder: true);
    }

    [Test]
    public async Task ShouldReturnEveryOrder_WhenUnassignedOnlyIsOff()
    {
        var (employee, numbers) = await WorkOrderSpecificationSteps.SeedUnassignedOrdersAsync();

        var specification = new WorkOrderSpecificationQuery();
        specification.MatchUnassignedOnly(false);
        specification.MatchCreator(employee);
        var orders = await WorkOrderQuerySteps.SearchAsync(specification);

        orders.Select(o => o.Number).ShouldBe([numbers[0], numbers[1], numbers[2], numbers[3]], ignoreOrder: true);
    }

    [Test]
    public async Task ShouldComposeWithOpenOnly_WhenUnassignedAndOpenOnly()
    {
        var (employee, numbers) = await WorkOrderSpecificationSteps.SeedUnassignedOrdersAsync();

        var specification = new WorkOrderSpecificationQuery();
        specification.MatchOpenOnly(true);
        specification.MatchUnassignedOnly(true);
        specification.MatchCreator(employee);
        var orders = await WorkOrderQuerySteps.SearchAsync(specification);

        orders.Select(o => o.Number).ShouldBe([numbers[1], numbers[2]], ignoreOrder: true);
    }
}
