using Bunit;
using ClearMeasure.Bootcamp.Core.Model;
using ClearMeasure.Bootcamp.Core.Services;
using ClearMeasure.Bootcamp.UI.Shared.Components;
using ClearMeasure.Bootcamp.UI.Shared.Models;
using ClearMeasure.Bootcamp.UnitTests.TestSupport;
using Shouldly;
using WorkOrderManagePage = ClearMeasure.Bootcamp.UI.Shared.Pages.WorkOrderManage;

namespace ClearMeasure.Bootcamp.UnitTests.UI.Shared.Components;

[TestFixture]
public class WorkOrderDateTrailTests
{
    [Test]
    public async Task ShouldShowTheModelDates()
    {
        var clock = FixedUtcClock.At(new DateTimeOffset(2026, 6, 15, 15, 0, 0, TimeSpan.Zero));
        var order = WorkOrderBuilder.Create()
            .CreatedBy(ObjectMother.Creator())
            .CreatedAt(clock.GetUtcNow().UtcDateTime.AddDays(-3))
            .Build();
        var model = WorkOrderManageModel.For(EditMode.Edit, order, clock, new ChurchCalendar(clock));
        await using var ctx = new BunitContext();

        var component = ctx.Render<WorkOrderDateTrail>(p => p.Add(c => c.Model, model));

        component.Find($"[data-testid='{WorkOrderManagePage.Elements.CreatedDate}']")
            .TextContent.ShouldBe(model.CreatedDate);
        component.Find($"[data-testid='{WorkOrderManagePage.Elements.CreatedRelativeTime}']")
            .TextContent.ShouldBe("3 days ago");
    }
}
