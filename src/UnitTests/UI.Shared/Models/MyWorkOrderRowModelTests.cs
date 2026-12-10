using ClearMeasure.Bootcamp.Core.Model;
using ClearMeasure.Bootcamp.UI.Shared.Models;
using ClearMeasure.Bootcamp.UnitTests.TestSupport;
using Shouldly;

namespace ClearMeasure.Bootcamp.UnitTests.UI.Shared.Models;

[TestFixture]
public class MyWorkOrderRowModelTests
{
    private static readonly DateTime UtcNow = new(2026, 1, 15, 12, 0, 0, DateTimeKind.Utc);

    [Test]
    public void ShouldLeaveAgeAndFlagEmptyWhenOrderHasNoDates()
    {
        var order = WorkOrderBuilder.Create().WithNumber("WO-030").WithStatus(WorkOrderStatus.Assigned).Build();
        order.CreatedDate.ShouldBeNull();
        order.AssignedDate.ShouldBeNull();

        var row = new MyWorkOrderRowModel(order, UtcNow);

        row.AgeText.ShouldBeEmpty();
        row.FlagText.ShouldBeEmpty();
        row.FlagTitle.ShouldBeNull();
        row.SortDate.ShouldBe(DateTime.MinValue);
    }

    [Test]
    public void ShouldDescribeOverdueOrder()
    {
        var order = WorkOrderBuilder.Create().WithNumber("WO-031").WithStatus(WorkOrderStatus.Assigned)
            .AssignedAt(UtcNow.AddDays(-8)).Build();

        var row = new MyWorkOrderRowModel(order, UtcNow);

        row.FlagText.ShouldBe("overdue");
        row.FlagTitle.ShouldBe("Sitting in Assigned for more than 7 days");
        row.BadgeCssClass.ShouldBe("status-badge--assigned");
    }

    [Test]
    public void ShouldUseNumberAsTooltipWhenTitleIsBlank()
    {
        var order = WorkOrderBuilder.Create().WithNumber("WO-032").WithTitle(string.Empty).Build();

        var row = new MyWorkOrderRowModel(order, UtcNow);

        row.Tooltip.ShouldBe("WO-032");
    }
}
