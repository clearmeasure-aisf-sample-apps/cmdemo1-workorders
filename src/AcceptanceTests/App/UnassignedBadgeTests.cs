using System.Globalization;
using ClearMeasure.Bootcamp.AcceptanceTests.Builders;
using ClearMeasure.Bootcamp.Core.Model;
using ClearMeasure.Bootcamp.Core.Model.StateCommands;
using ClearMeasure.Bootcamp.Core.Queries;
using ClearMeasure.Bootcamp.UI.Shared;
using ClearMeasure.Bootcamp.UI.Shared.Components;
using Shouldly;

namespace ClearMeasure.Bootcamp.AcceptanceTests.App;

/// <summary>
/// NavMenu unassigned-work-orders badge: visible with a live count while Draft work orders await
/// assignment, hidden when none remain, and navigable to the Draft-filtered work order list.
/// </summary>
[TestFixture]
public class UnassignedBadgeTests : AppAcceptanceTestBase
{
    [SetUp]
    public async Task Setup()
    {
        await LoginAsCurrentUser();
    }

    [Test, Retry(2)]
    public async Task Badge_ShouldBeVisible_WhenDraftWorkOrdersExist_AndNavigateToDraftFilter()
    {
        await SeedWorkOrderAsync(CurrentUser, WorkOrderStatus.Draft, new WorkOrderSeedFields
        {
            Title = $"[{TestTag}] Unassigned badge draft"
        });
        await Page.ReloadAsync();

        var badge = Page.GetByTestId(nameof(UnassignedBadge.Elements.UnassignedBadge));
        await Expect(badge).ToBeVisibleAsync();
        (await badge.GetAttributeAsync("href")).ShouldBe("workorder/search?Status=Draft");

        await badge.ClickAsync();
        await Page.WaitForURLAsync("**/workorder/search?Status=Draft");
    }

    [Test, Retry(2)]
    public async Task BadgeCount_ShouldIncrementOnCreate_AndDecrementOnAssign()
    {
        await Page.ReloadAsync();
        var before = await BadgeCountAsync();

        var created = await Mother.WorkOrderAsync(CurrentUser.UserName, WorkOrderStatus.Draft, new WorkOrderSeedFields
        {
            Title = $"[{TestTag}] Badge increment",
            AssigneeUserName = CurrentUser.UserName
        });
        await Page.ReloadAsync();
        (await BadgeCountAsync()).ShouldBe(before + 1);

        var order = await Bus.Send(new WorkOrderByNumberQuery(created.Number))
                    ?? throw new InvalidOperationException($"Seeded work order {created.Number} is missing.");
        await Bus.Send(new DraftToAssignedCommand(order, CurrentUser));
        await Page.ReloadAsync();

        (await BadgeCountAsync()).ShouldBe(before);
    }

    /// <summary>
    /// Reads the badge count, or 0 when the badge stays hidden because nothing is unassigned.
    /// The count loads asynchronously after every page render, so the badge gets up to 30 seconds
    /// to appear before a hidden badge is read as zero.
    /// </summary>
    private async Task<int> BadgeCountAsync()
    {
        var badge = Page.GetByTestId(nameof(UnassignedBadge.Elements.UnassignedBadge));
        var deadline = DateTime.UtcNow.AddSeconds(30);
        while (DateTime.UtcNow < deadline)
        {
            if (await badge.IsVisibleAsync())
            {
                var text = await badge.Locator("span.nav-badge").TextContentAsync() ?? string.Empty;
                var digits = new string(text.TakeWhile(char.IsDigit).ToArray());
                return int.Parse(digits, CultureInfo.InvariantCulture);
            }

            await Task.Delay(500);
        }

        return 0;
    }
}