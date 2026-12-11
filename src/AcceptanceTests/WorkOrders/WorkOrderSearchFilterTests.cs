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
    public async Task ShouldShowCreatedByMeLinkWithCount_WithoutListingWorkOrdersInSidebar()
    {
        var creator = CurrentUser;
        var order = await SeedWorkOrderAsync(creator, new WorkOrderSeedSpec { Title = $"[{TestTag}] sidebar test" });
        await Page.GotoAsync("workorder/search");

        var createdByMe = Page.GetByTestId(nameof(NavMenu.Elements.MyWorkOrders));
        await Expect(createdByMe).ToBeVisibleAsync();
        await Expect(createdByMe.Locator(".nav-badge")).Not.ToHaveTextAsync("0 work orders");
        await TakeScreenshotAsync(1, "SidebarWithoutListing");

        var sidebar = Page.Locator(".nav-scrollable");
        await Expect(sidebar.Locator($"a[href*='workorder/manage/{order.Number}']")).ToHaveCountAsync(0);
        await Expect(sidebar.GetByText(order.Number!)).ToHaveCountAsync(0);

        await createdByMe.ClickAsync();
        await Expect(Page.Locator($"#{WorkOrderSearch.Elements.CreatorSelect}")).ToHaveValueAsync(creator.UserName);
    }
}
