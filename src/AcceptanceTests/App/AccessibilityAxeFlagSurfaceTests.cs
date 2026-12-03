using ClearMeasure.Bootcamp.AcceptanceTests.Builders;
using ClearMeasure.Bootcamp.Core.Queries;
using ClearMeasure.Bootcamp.UI.Shared;
using ClearMeasure.Bootcamp.UI.Shared.Components;
using ClearMeasure.Bootcamp.UI.Shared.Pages;
using Deque.AxeCore.Playwright;
using System.Collections;

namespace ClearMeasure.Bootcamp.AcceptanceTests.App;

/// <summary>
/// Axe scans of feature-flag UI surfaces that page-load route scans never see: each surface
/// appears only after an interaction (bell click, typed search, row selection, UI status
/// change) or a query-string view (board view via ?View=Board). Every surface
/// is scanned in light and dark and fails on serious/critical violations, exactly like
/// <see cref="AccessibilityAxeTests"/>.
/// </summary>
[TestFixture]
[Parallelizable(ParallelScope.All)]
public class AccessibilityAxeFlagSurfaceTests : AppAcceptanceTestBase
{
    /// <summary>One case per feature-flag surface key.</summary>
    public static IEnumerable<string> SurfaceKeys()
    {
        yield return AccessibilityAxeFlagSurfaces.BoardView;
        yield return AccessibilityAxeFlagSurfaces.NotificationsPanel;
        yield return AccessibilityAxeFlagSurfaces.GlobalSearch;
        yield return AccessibilityAxeFlagSurfaces.SavedSearchViews;
        yield return AccessibilityAxeFlagSurfaces.BulkActions;
        yield return AccessibilityAxeFlagSurfaces.WorkOrderChat;
        yield return AccessibilityAxeFlagSurfaces.StatusHistory;
    }

    [TestCaseSource(nameof(SurfaceKeys))]
    [Retry(2)]
    public async Task Should_HaveNoSeriousOrCriticalAxeViolations_OnFlagSurface(string surfaceKey)
    {
        var lightFailures = new List<string>();
        var darkFailures = new List<string>();
        await ScanSurfaceAsync(surfaceKey, "light", lightFailures);
        await ScanSurfaceAsync(surfaceKey, "dark", darkFailures);
        lightFailures.ShouldBeEmpty();
        darkFailures.ShouldBeEmpty();
    }

    private async Task ScanSurfaceAsync(string surfaceKey, string theme, List<string> failures)
    {
        var prepared = await PrepareFor(surfaceKey)();
        await Page.AddInitScriptAsync($"localStorage.setItem('churchbulletin-theme', '{theme}');");
        await Page.GotoAsync(prepared.Url);
        await Steps[surfaceKey](prepared);
        await VerifyThemeAsync(theme);
        AxeSeriousOrCritical.Collect(await Page.RunAxe(), theme, prepared.Url, failures);
    }

    /// <summary>Seeded data for one surface scan: the URL to load and the seeded work order number.</summary>
    private sealed record SurfacePrep(string Url, string? WorkOrderNumber);

    /// <summary>Seeds the data a surface needs and returns what to load; keyed by surface name.</summary>
    private Dictionary<string, Func<Task<SurfacePrep>>> Preparations => new()
    {
        [AccessibilityAxeFlagSurfaces.BoardView] = SeedBoardRowAsync,
        [AccessibilityAxeFlagSurfaces.NotificationsPanel] = SeedSearchRowAsync,
        [AccessibilityAxeFlagSurfaces.GlobalSearch] = SeedSearchRowAsync,
        [AccessibilityAxeFlagSurfaces.SavedSearchViews] = SeedSearchRowAsync,
        [AccessibilityAxeFlagSurfaces.BulkActions] = SeedSearchRowAsync,
        [AccessibilityAxeFlagSurfaces.WorkOrderChat] = SeedManageDraftAsync,
        [AccessibilityAxeFlagSurfaces.StatusHistory] = SeedManageDraftAsync
    };

    private Func<Task<SurfacePrep>> PrepareFor(string surfaceKey) => Preparations[surfaceKey];

    /// <summary>Reaches each surface after the page load; keyed by surface name.</summary>
    private Dictionary<string, Func<SurfacePrep, Task>> Steps => new()
    {
        [AccessibilityAxeFlagSurfaces.BoardView] = _ => WaitForVisibleAsync(Page.GetByTestId(nameof(WorkOrderSearch.Elements.BoardView))),
        [AccessibilityAxeFlagSurfaces.NotificationsPanel] = _ => OpenNotificationsPanelAsync(),
        [AccessibilityAxeFlagSurfaces.GlobalSearch] = _ => TypeGlobalSearchAsync(),
        [AccessibilityAxeFlagSurfaces.SavedSearchViews] = _ => OpenSavedViewsMenuAsync(),
        [AccessibilityAxeFlagSurfaces.BulkActions] = SelectPreparedRowAsync,
        [AccessibilityAxeFlagSurfaces.WorkOrderChat] = OpenWorkOrderChatAsync,
        [AccessibilityAxeFlagSurfaces.StatusHistory] = ShowStatusHistoryAsync
    };

    private async Task<SurfacePrep> SeedSearchRowAsync()
    {
        var workOrder = await SeedWorkOrderRowAsync();
        return new SurfacePrep($"/workorder/search?Q={TestTag}", workOrder);
    }

    private async Task<SurfacePrep> SeedBoardRowAsync()
    {
        var workOrder = await SeedWorkOrderRowAsync();
        return new SurfacePrep($"/workorder/search?View=Board&Q={TestTag}", workOrder);
    }

    private async Task<string> SeedWorkOrderRowAsync()
    {
        var workOrder = await Mother.WorkOrderAsync(CurrentUser.UserName, WorkOrderStatus.Draft, new WorkOrderSeedFields
        {
            Title = $"[{TestTag}] axe flag surface",
            Priority = WorkOrderPriority.Medium
        });
        return workOrder.Number;
    }

    private async Task<SurfacePrep> SeedManageDraftAsync()
    {
        var workOrder = await Mother.WorkOrderAsync(CurrentUser.UserName, WorkOrderStatus.Draft, new WorkOrderSeedFields
        {
            Title = $"[{TestTag}] axe flag surface",
            Description = "Draft created for the flag surface axe scan."
        });
        return new SurfacePrep($"/workorder/manage/{Uri.EscapeDataString(workOrder.Number)}?mode=Edit", workOrder.Number);
    }

    private async Task OpenNotificationsPanelAsync()
    {
        await Click(nameof(MainLayout.Elements.NotificationsButton));
        await WaitForVisibleAsync(Page.Locator(".notifications-panel"));
    }

    private async Task TypeGlobalSearchAsync()
    {
        var input = Page.GetByTestId(nameof(GlobalSearchBox.Elements.GlobalSearchInput));
        await WaitForVisibleAsync(input);
        await input.FocusAsync();
        await input.FillAsync("wo");
        await Expect(input).ToHaveValueAsync("wo");
    }

    private async Task OpenSavedViewsMenuAsync()
    {
        await Click(nameof(WorkOrderSearch.Elements.SavedViewsButton));
        await Page.WaitForFunctionAsync(
            "() => { const menu = document.querySelector('#saved-views-menu'); return menu !== null && menu.hidden === false; }");
    }

    private async Task SelectPreparedRowAsync(SurfacePrep prepared)
    {
        var checkbox = Page.GetByTestId(nameof(WorkOrderSearch.Elements.RowCheckbox) + prepared.WorkOrderNumber);
        await WaitForVisibleAsync(checkbox);
        await checkbox.CheckAsync();
        await WaitForVisibleAsync(Page.GetByTestId(nameof(WorkOrderBulkActionBar.Elements.BulkActionBar)));
    }

    private async Task OpenWorkOrderChatAsync(SurfacePrep prepared)
    {
        var order = await AssignPreparedDraftAsync(prepared.WorkOrderNumber!);
        await ClickWorkOrderNumberFromSearchPage(order);
        await WaitForVisibleAsync(Page.GetByTestId(nameof(WorkOrderChat.Elements.WorkOrderChatTooltip)));
    }

    private async Task ShowStatusHistoryAsync(SurfacePrep prepared)
    {
        var order = await AssignPreparedDraftAsync(prepared.WorkOrderNumber!);
        await ClickWorkOrderNumberFromSearchPage(order);
        await WaitForVisibleAsync(Page.GetByTestId(nameof(WorkOrderManage.Elements.StatusHistoryRow)));
    }

    /// <summary>
    /// Opens the prepared draft, assigns it through the UI (records the Draft to Assigned
    /// status change), and returns the rehydrated work order. Ends on the search page.
    /// </summary>
    private async Task<WorkOrder> AssignPreparedDraftAsync(string workOrderNumber)
    {
        await WaitForNewWorkOrderFormReadyAsync();
        var order = (await Bus.Send(new WorkOrderByNumberQuery(workOrderNumber)))
            ?? throw new InvalidOperationException($"Prepared work order {workOrderNumber} is missing.");
        await AssignExistingWorkOrder(order, CurrentUser.UserName);
        return order;
    }

    private static Task WaitForVisibleAsync(ILocator locator) =>
        locator.WaitForAsync(new LocatorWaitForOptions
        {
            State = WaitForSelectorState.Visible,
            Timeout = 60_000
        });

    private async Task VerifyThemeAsync(string theme)
    {
        var actual = await Page.EvaluateAsync<string>("() => document.documentElement.getAttribute('data-theme')");
        actual.ShouldBe(theme, $"theme attribute after navigating to the surface");
    }
}
