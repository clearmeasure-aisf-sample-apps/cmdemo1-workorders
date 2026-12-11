using Bunit;
using ClearMeasure.Bootcamp.UI.Shared.Components;
using ClearMeasure.Bootcamp.UI.Shared.Models;
using ClearMeasure.Bootcamp.UnitTests.TestSupport;
using Shouldly;

namespace ClearMeasure.Bootcamp.UnitTests.UI.Shared.Components;

[TestFixture]
public class MyWorkOrderListTests
{
    [Test]
    public async Task ShouldRenderRowsInTheOrderGiven()
    {
        await using var ctx = new BunitContext();
        var utcNow = new DateTime(2026, 1, 15, 12, 0, 0, DateTimeKind.Utc);
        List<MyWorkOrderRowModel> rows =
        [
            new(WorkOrderBuilder.Create().WithNumber("WO-041").Build(), utcNow),
            new(WorkOrderBuilder.Create().WithNumber("WO-040").Build(), utcNow)
        ];

        var component = ctx.Render<MyWorkOrderList>(parameters => parameters.Add(list => list.Rows, rows));

        component.FindAll("a").Select(link => link.GetAttribute("data-testid"))
            .ShouldBe(["MyWorkOrderRow-WO-041", "MyWorkOrderRow-WO-040"]);
    }
}
