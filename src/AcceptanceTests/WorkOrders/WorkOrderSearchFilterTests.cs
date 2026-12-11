using System.Text.RegularExpressions;
using ClearMeasure.Bootcamp.UI.Shared;
using ClearMeasure.Bootcamp.UI.Shared.Pages;

namespace ClearMeasure.Bootcamp.AcceptanceTests.WorkOrders;

[Parallelizable(ParallelScope.All)]
public class WorkOrderSearchFilterTests : WorkOrderAcceptanceTestBase
{
    [SetUp]
    public async Task Setup()
    {
        await LoginAsCurrentUser();
    }

    [Test, Retry(2)]
    public async Task ShouldFilterWorkOrdersByRoomUsingUrlParameter()
    {
        // Arrange & Act
        await Page.GotoAsync("workorder/search?Building=Sanctuary&Room=101");

        // Assert
        await Expect(Page).ToHaveTitleAsync(new Regex("Search"));
    }

    [Test, Retry(2)]
    public async Task ShouldFilterWorkOrdersWithNoRoomUsingUrlParameter()
    {
        // Arrange & Act
        await Page.GotoAsync("workorder/search?NoRoom=true");

        // Assert
        await Expect(Page).ToHaveTitleAsync(new Regex("Search"));
    }

    [Test, Retry(2)]
    public async Task Should_ShowUnassignedOnly_WhenToggleIsChecked()
    {
        var assignee = await SeedEmployeeAsync();
        var unassigned = await SeedWorkOrderAsync(CurrentUser,
            new WorkOrderSeedSpec { Status = WorkOrderStatus.Draft, Title = $"[{TestTag}] unassigned only" });
        var assigned = await SeedWorkOrderAsync(CurrentUser,
            new WorkOrderSeedSpec { Status = WorkOrderStatus.Assigned, Assignee = assignee, Title = $"[{TestTag}] assigned only" });

        await OpenSearchScopedToTestTagAsync();
        var tableRows = Page.Locator(".grid-data tbody tr");
        await ExpectRowCountAsync(tableRows, unassigned.Title!, 1);
        await ExpectRowCountAsync(tableRows, assigned.Title!, 1);

        var toggle = Page.Locator($"#{WorkOrderSearch.Elements.UnassignedOnlyToggle}");
        await toggle.CheckAsync();
        await WaitForSearchResultsAsync();
        await ExpectRowCountAsync(tableRows, unassigned.Title!, 1);
        await ExpectRowCountAsync(tableRows, assigned.Title!, 0);
        await Expect(Page).ToHaveURLAsync(new Regex("UnassignedOnly=true"));

        await toggle.UncheckAsync();
        await WaitForSearchResultsAsync();
        await ExpectRowCountAsync(tableRows, unassigned.Title!, 1);
        await ExpectRowCountAsync(tableRows, assigned.Title!, 1);
        Page.Url.ShouldNotContain("UnassignedOnly=true");
    }

    private async Task OpenSearchScopedToTestTagAsync()
    {
        await Click(nameof(NavMenu.Elements.Search));
        await Page.WaitForURLAsync("**/workorder/search");
        await Page.EvaluateAsync("u => Blazor.navigateTo(u)", $"/workorder/search?Q={TestTag}");
        await WaitForSearchResultsAsync();
    }

    private Task WaitForSearchResultsAsync() =>
        Page.Locator(".grid-data tbody").WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Visible, Timeout = 30_000 });

    private Task ExpectRowCountAsync(ILocator tableRows, string title, int count) =>
        Expect(tableRows.Filter(new() { HasText = title })).ToHaveCountAsync(count);
}
