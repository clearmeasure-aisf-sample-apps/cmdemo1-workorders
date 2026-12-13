using ClearMeasure.Bootcamp.Core.Queries;
using ClearMeasure.Bootcamp.UI.Shared;
using ClearMeasure.Bootcamp.UI.Shared.Components;
using ClearMeasure.Bootcamp.UI.Shared.Pages;

namespace ClearMeasure.Bootcamp.AcceptanceTests.WorkOrders;

[Parallelizable(ParallelScope.All)]
public class WorkOrderSearchBulkPriorityTests : WorkOrderAcceptanceTestBase
{
    [SetUp]
    public async Task Setup()
    {
        await LoginAsCurrentUser();
    }

    [Test, Retry(2)]
    public async Task ShouldBulkSetPriority_AndReportSkipped()
    {
        var (lowDraft, mediumDraft, completed) = await SeedBulkPriorityOrdersAsync();

        await OpenSearchForCreatorAsync();
        await Expect(Rows()).ToHaveCountAsync(3);
        await RowCheckbox(lowDraft).CheckAsync();
        await RowCheckbox(mediumDraft).CheckAsync();
        await RowCheckbox(completed).CheckAsync();

        await Page.GetByTestId(nameof(WorkOrderBulkActionBar.Elements.BulkPrioritySelect)).SelectOptionAsync("High");
        await Page.GetByTestId(nameof(WorkOrderBulkActionBar.Elements.BulkPriorityButton)).ClickAsync();

        await Expect(Page.GetByTestId(nameof(WorkOrderSearch.Elements.BulkOutcome))).ToHaveTextAsync("2 updated, 1 skipped");
        (await Bus.Send(new WorkOrderByNumberQuery(lowDraft.Number!)))!.Priority.ShouldBe(WorkOrderPriority.High);
        (await Bus.Send(new WorkOrderByNumberQuery(mediumDraft.Number!)))!.Priority.ShouldBe(WorkOrderPriority.High);
        (await Bus.Send(new WorkOrderByNumberQuery(completed.Number!)))!.Priority.ShouldBe(WorkOrderPriority.Medium);
    }

    private async Task<(WorkOrder Low, WorkOrder Medium, WorkOrder Completed)> SeedBulkPriorityOrdersAsync()
    {
        var low = await SeedWorkOrderAsync(CurrentUser, new WorkOrderSeedSpec
        {
            Status = WorkOrderStatus.Draft,
            Priority = WorkOrderPriority.Low,
            Title = $"[{TestTag}] bulk priority low"
        });
        var medium = await SeedWorkOrderAsync(CurrentUser, new WorkOrderSeedSpec
        {
            Status = WorkOrderStatus.Draft,
            Priority = WorkOrderPriority.Medium,
            Title = $"[{TestTag}] bulk priority medium"
        });
        var completed = await SeedWorkOrderAsync(CurrentUser, new WorkOrderSeedSpec
        {
            Status = WorkOrderStatus.Complete,
            Priority = WorkOrderPriority.Medium,
            Title = $"[{TestTag}] bulk priority complete",
            Assignee = CurrentUser
        });
        return (low, medium, completed);
    }

    private async Task OpenSearchForCreatorAsync()
    {
        await Click(nameof(NavMenu.Elements.Search));
        await Page.WaitForURLAsync("**/workorder/search**");
        var creator = Page.Locator($"#{WorkOrderSearch.Elements.CreatorSelect}");
        await Expect(creator).ToBeVisibleAsync();
        await Expect(creator.Locator($"option[value='{CurrentUser.UserName}']")).ToHaveCountAsync(1);
        await creator.SelectOptionAsync(CurrentUser.UserName);
        await Expect(creator).ToHaveValueAsync(CurrentUser.UserName);
    }

    private ILocator RowCheckbox(WorkOrder order) =>
        Page.GetByTestId($"{WorkOrderSearch.Elements.RowCheckbox}{order.Number}");

    private ILocator Rows() => Page.Locator(".grid-data tbody tr");
}
