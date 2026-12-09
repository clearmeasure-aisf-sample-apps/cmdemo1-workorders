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

        order = await ClickWorkOrderNumberFromSearchPage(order);

        await Expect(Page.GetByTestId(nameof(WorkOrderManage.Elements.CommentRow)).First)
            .ToContainTextAsync(text);
        await Expect(Page.GetByTestId(nameof(WorkOrderManage.Elements.CommentAuthor)).First)
            .ToContainTextAsync(CurrentUser.GetFullName());
    }
}
