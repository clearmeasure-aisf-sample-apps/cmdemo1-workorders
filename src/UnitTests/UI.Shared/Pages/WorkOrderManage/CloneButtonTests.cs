using Bunit;
using Shouldly;
using WorkOrderManagePage = ClearMeasure.Bootcamp.UI.Shared.Pages.WorkOrderManage;

namespace ClearMeasure.Bootcamp.UnitTests.UI.Shared.Pages.WorkOrderManage;

[TestFixture]
public class CloneButtonTests
{
    [Test]
    public async Task WorkOrderManage_ShouldRenderCloneButton()
    {
        var workOrderId = Guid.NewGuid();
        var page = ExistingOrderPage(workOrderId).NavigateTo($"/workorder/manage/{workOrderId}");
        await using var ctx = page.Build();
        var component = page.Render(ctx);

        var cloneButton = await component.WaitForElementAsync(
            WorkOrderManageSteps.TestId(WorkOrderManagePage.Elements.CloneWorkOrder));

        cloneButton.ShouldNotBeNull();
        cloneButton.TextContent.ShouldContain("Clone");
    }

    [Test]
    public async Task WorkOrderManage_ShouldNotRenderCloneButton_WhenNewWorkOrder()
    {
        var page = WorkOrderManagePageContext.Create()
            .SignedInAs(WorkOrderManageSteps.Viewer())
            .WithJsRuntime(new WorkOrderManageClipboard())
            .WithNewOrder(o => o.WithId(Guid.NewGuid()).WithNumber("WO-NEW").WithTitle("New").AsBrandNew());
        await using var ctx = page.Build();
        var component = page.Render(ctx);

        component.FindAll(WorkOrderManageSteps.TestId(WorkOrderManagePage.Elements.CloneWorkOrder)).ShouldBeEmpty();
    }

    private static WorkOrderManagePageContext ExistingOrderPage(Guid workOrderId) =>
        WorkOrderManagePageContext.Create()
            .SignedInAs(WorkOrderManageSteps.Viewer())
            .WithJsRuntime(new WorkOrderManageClipboard())
            .WithNewOrder(o => o.WithId(workOrderId).WithNumber("WO-EXISTING").WithTitle("Test Work Order"));
}
