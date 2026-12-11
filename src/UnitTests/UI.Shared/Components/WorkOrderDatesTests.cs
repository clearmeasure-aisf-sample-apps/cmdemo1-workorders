using Bunit;
using ClearMeasure.Bootcamp.Core.Services;
using ClearMeasure.Bootcamp.UI.Shared.Components;
using ClearMeasure.Bootcamp.UI.Shared.Models;
using ClearMeasure.Bootcamp.UI.Shared.Pages;
using ClearMeasure.Bootcamp.UnitTests.TestSupport;
using Shouldly;

namespace ClearMeasure.Bootcamp.UnitTests.UI.Shared.Components;

[TestFixture]
public class WorkOrderDatesTests
{
    [Test]
    public async Task ShouldShowTheModelsDates_WhenRendered()
    {
        var workOrder = WorkOrderBuilder.Create()
            .CreatedBy(EmployeeBuilder.Create("creator1").WithFirstName("C").WithLastName("One").Build())
            .CreatedAt(new DateTime(2025, 1, 1, 8, 0, 0, DateTimeKind.Utc))
            .AssignedAt(new DateTime(2025, 1, 2, 8, 0, 0, DateTimeKind.Utc))
            .CompletedAt(new DateTime(2025, 1, 3, 8, 0, 0, DateTimeKind.Utc))
            .Build();
        var model = WorkOrderManageModel.For(
            EditMode.Edit, workOrder, TimeProvider.System, new ChurchCalendar(TimeProvider.System));
        await using var ctx = ComponentContextBuilder.WithStubBuses();

        var cut = ctx.Render<WorkOrderDates>(parameters => parameters.Add(p => p.Model, model));

        cut.Find($"[data-testid='{nameof(WorkOrderManage.Elements.CreatedDate)}']").TextContent.ShouldBe(model.CreatedDate);
        cut.Find($"[data-testid='{nameof(WorkOrderManage.Elements.AssignedDate)}']").TextContent.ShouldBe(model.AssignedDate);
        cut.Find($"[data-testid='{nameof(WorkOrderManage.Elements.CompletedDate)}']").TextContent.ShouldBe(model.CompletedDate);
    }
}
