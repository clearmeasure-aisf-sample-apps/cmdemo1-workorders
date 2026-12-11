using ClearMeasure.Bootcamp.UI.Shared.Pages;

namespace ClearMeasure.Bootcamp.AcceptanceTests.WorkOrders;

[Parallelizable(ParallelScope.All)]
public class WorkOrderCloneTests : WorkOrderAcceptanceTestBase
{
    [Test, Retry(2)]
    public async Task ShouldCloneAssignedWorkOrderIntoNewDraft()
    {
        await LoginAsCurrentUser();
        var assignee = await SeedEmployeeAsync();
        var source = await SeedWorkOrderAsync(CurrentUser, new WorkOrderSeedSpec
        {
            Status = WorkOrderStatus.Assigned,
            Assignee = assignee,
            Title = $"Clone source {TestTag}",
            RoomNumber = "B-204"
        });
        await Page.GotoAsync($"/workorder/manage/{source.Number}?mode=Edit");
        await Expect(Page.GetByTestId(nameof(WorkOrderManage.Elements.WorkOrderNumber))).ToHaveTextAsync(source.Number!);

        await Click(nameof(WorkOrderManage.Elements.CloneWorkOrder));

        await Expect(Page.GetByTestId(nameof(WorkOrderManage.Elements.Status))).ToHaveTextAsync(WorkOrderStatus.Draft.FriendlyName);
        await Expect(Page.GetByTestId(nameof(WorkOrderManage.Elements.WorkOrderNumber))).Not.ToHaveTextAsync(source.Number!);
        await Expect(Page.GetByTestId(nameof(WorkOrderManage.Elements.Title))).ToHaveValueAsync(source.Title!);
        await Expect(Page.GetByTestId(nameof(WorkOrderManage.Elements.Description))).ToHaveValueAsync(source.Description!);
        await Expect(Page.GetByTestId(nameof(WorkOrderManage.Elements.RoomNumber))).ToHaveValueAsync(source.RoomNumber!);
        await Expect(Page.GetByTestId(nameof(WorkOrderManage.Elements.Assignee))).Not.ToHaveValueAsync(assignee.UserName);
    }
}
