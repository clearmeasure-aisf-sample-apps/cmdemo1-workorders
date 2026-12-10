using Bunit;
using ClearMeasure.Bootcamp.UnitTests.TestSupport;
using Shouldly;
using WorkOrderManagePage = ClearMeasure.Bootcamp.UI.Shared.Pages.WorkOrderManage;

namespace ClearMeasure.Bootcamp.UnitTests.UI.Shared.Pages.WorkOrderManage;

[TestFixture]
public class ReloadOnNavigationTests
{
    [Test]
    public async Task ShouldLoadTheOtherWorkOrder_WhenTheSamePageIsGivenAnotherNumber()
    {
        var workOrder = WorkOrderBuilder.Create()
            .WithId(Guid.NewGuid())
            .WithNumber("WO-FIRST")
            .CreatedBy(WorkOrderManageSteps.Viewer())
            .Build();
        var page = WorkOrderManagePageContext.Create()
            .SignedInAs(WorkOrderManageSteps.Viewer())
            .WithJsRuntime(new WorkOrderManageClipboard())
            .Editing(workOrder);
        await using var ctx = page.Build();
        var component = page.Render(ctx);
        await component.WaitForElementAsync(
            WorkOrderManageSteps.TestId(WorkOrderManagePage.Elements.CloneWorkOrder));
        var hitsBefore = page.Bus.WorkOrderByNumberHits;

        component.Render(parameters => parameters.Add(p => p.Id, "WO-SECOND"));

        await component.WaitForAssertionAsync(() => page.Bus.WorkOrderByNumberHits.ShouldBe(hitsBefore + 1));
    }
}
