using ClearMeasure.Bootcamp.UI.Shared.Pages;

namespace ClearMeasure.Bootcamp.AcceptanceTests.WorkOrders;

[TestFixture]
[Parallelizable(ParallelScope.All)]
public class WorkOrderCommentsTests : WorkOrderAcceptanceTestBase
{
    [Test, Retry(2)]
    public async Task WorkOrderComments_ShouldDisplayWhenEmpty_ThenPersistAfterAdding()
    {
        await LoginAsCurrentUser();

        var order = await CreateAndSaveNewWorkOrder();
        order = await ClickWorkOrderNumberFromSearchPage(order);

        var emptyState = Page.GetByTestId(nameof(WorkOrderManage.Elements.CommentEmpty)).First;
        await Expect(emptyState).ToContainTextAsync("No comments yet.");

        const string text = "Checked the pump room: filter looks clogged. Added a comment from acceptance.";
        await Input(nameof(WorkOrderManage.Elements.CommentInput), text);
        await Click(nameof(WorkOrderManage.Elements.CommentAdd));

        var commentRow = Page.GetByTestId(nameof(WorkOrderManage.Elements.CommentRow)).First;
        await Expect(commentRow).ToContainTextAsync(text);
        await Expect(Page.GetByTestId(nameof(WorkOrderManage.Elements.CommentAuthor)).First)
            .ToContainTextAsync(CurrentUser.GetFullName());
        await Expect(emptyState).ToBeHiddenAsync();

        // The add box stays on the manage page (nothing navigates to search), so verify
        // persistence with a reload of the same manage URL instead of the search-page helper.
        await Page.ReloadAsync();
        await Expect(Page.GetByTestId(nameof(WorkOrderManage.Elements.WorkOrderNumber))).ToHaveTextAsync(order.Number!);

        await Expect(Page.GetByTestId(nameof(WorkOrderManage.Elements.CommentRow)).First)
            .ToContainTextAsync(text);
        await Expect(Page.GetByTestId(nameof(WorkOrderManage.Elements.CommentAuthor)).First)
            .ToContainTextAsync(CurrentUser.GetFullName());
    }
}
