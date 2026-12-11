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
        var creator = CurrentUser;
        var assignee = await SeedEmployeeAsync();
        var unassigned = await SeedWorkOrderAsync(creator,
            new WorkOrderSeedSpec { Status = WorkOrderStatus.Draft, Title = $"[{TestTag}] unassigned only" });
        var assigned = await SeedWorkOrderAsync(creator,
            new WorkOrderSeedSpec { Status = WorkOrderStatus.Assigned, Assignee = assignee, Title = $"[{TestTag}] assigned only" });

        // Arrange: open the search scoped to this test's tag so the list holds only these two rows.
        await Click(nameof(NavMenu.Elements.Search));
        await Page.WaitForURLAsync("**/workorder/search");
        await Page.EvaluateAsync("u => Blazor.navigateTo(u)", $"/workorder/search?Q={TestTag}");
        await Page.Locator(".grid-data tbody").WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Visible, Timeout = 30_000 });

        var tableRows = Page.Locator(".grid-data tbody tr");
        await Expect(tableRows.Filter(new() { HasText = unassigned.Title })).ToHaveCountAsync(1);
        await Expect(tableRows.Filter(new() { HasText = assigned.Title })).ToHaveCountAsync(1);

        // Act: turn the Unassigned-only filter on.
        var toggle = Page.Locator($"#{WorkOrderSearch.Elements.UnassignedOnlyToggle}");
        await toggle.CheckAsync();
        await Page.Locator(".grid-data tbody").WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Visible, Timeout = 30_000 });

        // Assert: only the unassigned row remains and the URL carries the flag.
        await Expect(tableRows.Filter(new() { HasText = unassigned.Title })).ToHaveCountAsync(1);
        await Expect(tableRows.Filter(new() { HasText = assigned.Title })).ToHaveCountAsync(0);
        await Expect(Page).ToHaveURLAsync(new Regex("UnassignedOnly=true"));

        // Act: turn the filter back off.
        await toggle.UncheckAsync();
        await Page.Locator(".grid-data tbody").WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Visible, Timeout = 30_000 });

        // Assert: the full list is restored and the flag leaves the URL.
        await Expect(tableRows.Filter(new() { HasText = unassigned.Title })).ToHaveCountAsync(1);
        await Expect(tableRows.Filter(new() { HasText = assigned.Title })).ToHaveCountAsync(1);
        Page.Url.ShouldNotContain("UnassignedOnly=true");
    }
}
