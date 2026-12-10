using System.Globalization;
using System.Text.RegularExpressions;
using ClearMeasure.Bootcamp.Core.Model.StateCommands;
using ClearMeasure.Bootcamp.Core.Queries;
using ClearMeasure.Bootcamp.Core.Services;
using ClearMeasure.Bootcamp.UI.Shared;
using ClearMeasure.Bootcamp.UI.Shared.Pages;

namespace ClearMeasure.Bootcamp.AcceptanceTests.WorkOrders;

[Parallelizable(ParallelScope.All)]
public class WorkOrderDueDateTests : WorkOrderAcceptanceTestBase
{
    private const string DueTodayBackground = "rgb(254, 240, 138)";
    private const string OverdueBackground = "rgb(254, 202, 202)";

    [Test, Retry(2)]
    public async Task ShouldSaveEmptyDueDateAndShowBlankOnSearch()
    {
        await LoginAsCurrentUser();

        var order = Faker<WorkOrder>();
        order.Title = $"[{TestTag}] empty due date";
        order.Number = null;
        order.DueDate = null;

        await Click(nameof(NavMenu.Elements.NewWorkOrder));
        await Page.WaitForURLAsync("**/workorder/manage?mode=New");

        var woNumberLocator = Page.GetByTestId(nameof(WorkOrderManage.Elements.WorkOrderNumber));
        await Expect(woNumberLocator).ToBeVisibleAsync(new LocatorAssertionsToBeVisibleOptions { Timeout = 30_000 });
        order.Number = await woNumberLocator.InnerTextAsync();

        await Input(nameof(WorkOrderManage.Elements.Title), order.Title);
        await Input(nameof(WorkOrderManage.Elements.Description), order.Description);
        await Input(nameof(WorkOrderManage.Elements.RoomNumber), order.RoomNumber);

        var dueDateInput = Page.GetByTestId(nameof(WorkOrderManage.Elements.DueDate));
        await Expect(dueDateInput).ToBeVisibleAsync();
        await Expect(dueDateInput).ToHaveValueAsync(string.Empty);

        var saveButtonTestId = nameof(WorkOrderManage.Elements.CommandButton) + SaveDraftCommand.Name;
        await Click(saveButtonTestId);
        await Page.WaitForURLAsync("**/workorder/search", new PageWaitForURLOptions { Timeout = 90_000 });

        var dueDateCell = Page.GetByTestId(nameof(WorkOrderSearch.Elements.DueDateCell) + order.Number);
        await Expect(dueDateCell).ToBeAttachedAsync();
        await Expect(dueDateCell).ToHaveTextAsync("–");

        var rehydrated = await Bus.Send(new WorkOrderByNumberQuery(order.Number!));
        rehydrated.ShouldNotBeNull();
        rehydrated.DueDate.ShouldBeNull();
    }

    [Test, Retry(2)]
    public async Task ShouldPersistDueDateOnManageAndSearch()
    {
        await LoginAsCurrentUser();

        var order = Faker<WorkOrder>();
        order.Title = $"[{TestTag}] set due date";
        order.Number = null;
        var dueDate = ChurchTimeZone.Today(TimeProvider.System).AddDays(7);

        await Click(nameof(NavMenu.Elements.NewWorkOrder));
        await Page.WaitForURLAsync("**/workorder/manage?mode=New");

        var woNumberLocator = Page.GetByTestId(nameof(WorkOrderManage.Elements.WorkOrderNumber));
        await Expect(woNumberLocator).ToBeVisibleAsync(new LocatorAssertionsToBeVisibleOptions { Timeout = 30_000 });
        order.Number = await woNumberLocator.InnerTextAsync();

        await Input(nameof(WorkOrderManage.Elements.Title), order.Title);
        await Input(nameof(WorkOrderManage.Elements.Description), order.Description);
        await Page.GetByTestId(nameof(WorkOrderManage.Elements.DueDate))
            .FillAsync(dueDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));

        var saveButtonTestId = nameof(WorkOrderManage.Elements.CommandButton) + SaveDraftCommand.Name;
        await Click(saveButtonTestId);
        await Page.WaitForURLAsync("**/workorder/search", new PageWaitForURLOptions { Timeout = 90_000 });

        var expectedDisplay = dueDate.ToString("d", CultureInfo.GetCultureInfo("en-US"));
        var dueDateCell = Page.GetByTestId(nameof(WorkOrderSearch.Elements.DueDateCell) + order.Number);
        await Expect(dueDateCell).ToContainTextAsync(expectedDisplay);

        await ClickWorkOrderNumberFromSearchPage(order);
        var dueDateInput = Page.GetByTestId(nameof(WorkOrderManage.Elements.DueDate));
        await Expect(dueDateInput).ToHaveValueAsync(dueDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));

        var rehydrated = await Bus.Send(new WorkOrderByNumberQuery(order.Number!));
        rehydrated!.DueDate.ShouldBe(dueDate);
    }

    [Test, Retry(2)]
    public async Task ShouldSetDueDateWithQuickButtonAndPersistIt()
    {
        await LoginAsCurrentUser();
        var order = await CreateDraftOrderForQuickDueDateAsync($"[{TestTag}] quick due date");
        var expected = ChurchTimeZone.Today(TimeProvider.System).AddDays(1);

        await Click(nameof(WorkOrderManage.Elements.DueDateQuickTomorrow));
        await ExpectDueDateInputAsync(expected);

        var saveButtonTestId = nameof(WorkOrderManage.Elements.CommandButton) + SaveDraftCommand.Name;
        await Click(saveButtonTestId);
        await Page.WaitForURLAsync("**/workorder/search", new PageWaitForURLOptions { Timeout = 90_000 });

        var dueDateCell = Page.GetByTestId(nameof(WorkOrderSearch.Elements.DueDateCell) + order.Number);
        await Expect(dueDateCell).ToBeAttachedAsync();
        await Expect(dueDateCell).ToContainTextAsync(expected.ToString("d", CultureInfo.GetCultureInfo("en-US")));

        await ClickWorkOrderNumberFromSearchPage(order);
        await ExpectDueDateInputAsync(expected);

        var rehydrated = await Bus.Send(new WorkOrderByNumberQuery(order.Number!));
        rehydrated!.DueDate.ShouldBe(expected);
    }

    private async Task<WorkOrder> CreateDraftOrderForQuickDueDateAsync(string title)
    {
        var order = Faker<WorkOrder>();
        order.Title = title;
        order.Number = null;

        await Click(nameof(NavMenu.Elements.NewWorkOrder));
        await Page.WaitForURLAsync("**/workorder/manage?mode=New");

        var woNumberLocator = Page.GetByTestId(nameof(WorkOrderManage.Elements.WorkOrderNumber));
        await Expect(woNumberLocator).ToBeVisibleAsync(new LocatorAssertionsToBeVisibleOptions { Timeout = 30_000 });
        order.Number = await woNumberLocator.InnerTextAsync();

        await Input(nameof(WorkOrderManage.Elements.Title), order.Title);
        await Input(nameof(WorkOrderManage.Elements.Description), order.Description);
        return order;
    }

    private async Task ExpectDueDateInputAsync(DateOnly expected)
    {
        await Expect(Page.GetByTestId(nameof(WorkOrderManage.Elements.DueDate)))
            .ToHaveValueAsync(expected.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
    }

    [Test, Retry(2)]
    public async Task ShouldRefusePastDueDateOnCreateThenSaveToday()
    {
        await LoginAsCurrentUser();

        var order = Faker<WorkOrder>();
        order.Title = $"[{TestTag}] past due date refused";
        order.Number = null;

        await Click(nameof(NavMenu.Elements.NewWorkOrder));
        await Page.WaitForURLAsync("**/workorder/manage?mode=New");

        var woNumberLocator = Page.GetByTestId(nameof(WorkOrderManage.Elements.WorkOrderNumber));
        await Expect(woNumberLocator).ToBeVisibleAsync(new LocatorAssertionsToBeVisibleOptions { Timeout = 30_000 });
        order.Number = await woNumberLocator.InnerTextAsync();

        await Input(nameof(WorkOrderManage.Elements.Title), order.Title);
        await Input(nameof(WorkOrderManage.Elements.Description), order.Description ?? "desc");

        var today = ChurchTimeZone.Today(TimeProvider.System);
        var dueDateInput = Page.GetByTestId(nameof(WorkOrderManage.Elements.DueDate));
        await dueDateInput.FillAsync(today.AddDays(-1).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));

        var saveButtonTestId = nameof(WorkOrderManage.Elements.CommandButton) + SaveDraftCommand.Name;
        await Click(saveButtonTestId);

        await Expect(Page.GetByTestId(nameof(WorkOrderManage.Elements.DueDateValidation)))
            .ToContainTextAsync(WorkOrder.DueDateInThePastMessage);
        await Page.WaitForURLAsync("**/workorder/manage?mode=New");

        await dueDateInput.FillAsync(today.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
        await Click(saveButtonTestId);
        await Page.WaitForURLAsync("**/workorder/search", new PageWaitForURLOptions { Timeout = 90_000 });

        var dueDateCell = Page.GetByTestId(nameof(WorkOrderSearch.Elements.DueDateCell) + order.Number);
        await Expect(dueDateCell).ToContainTextAsync(today.ToString("d", CultureInfo.GetCultureInfo("en-US")));
    }

    [Test, Retry(2)]
    public async Task ShouldColorDueTodayYellowAndOverdueRed_AndRemoveColorWhenCompleteOrCancelled()
    {
        await LoginAsCurrentUser();
        var today = ChurchTimeZone.Today(TimeProvider.System);
        var overdue = today.AddDays(-2);

        var todayOrder = await SeedWorkOrderAsync(CurrentUser, new WorkOrderSeedSpec { DueDate = today, Title = $"[{TestTag}] due today" });
        var overdueOrder = await SeedWorkOrderAsync(CurrentUser, new WorkOrderSeedSpec { DueDate = overdue, Title = $"[{TestTag}] overdue" });

        await OpenSearchAsync();

        var todayCell = Page.GetByTestId(nameof(WorkOrderSearch.Elements.DueDateCell) + todayOrder.Number);
        var overdueCell = Page.GetByTestId(nameof(WorkOrderSearch.Elements.DueDateCell) + overdueOrder.Number);
        await Expect(todayCell).ToBeAttachedAsync(new LocatorAssertionsToBeAttachedOptions { Timeout = 30_000 });
        await Expect(overdueCell).ToBeAttachedAsync(new LocatorAssertionsToBeAttachedOptions { Timeout = 30_000 });
        await Expect(todayCell).ToHaveClassAsync(new Regex("due-date-today"));
        await Expect(overdueCell).ToHaveClassAsync(new Regex("due-date-overdue"));

        var completedOrder = await SeedWorkOrderAsync(CurrentUser, new WorkOrderSeedSpec { Status = WorkOrderStatus.Complete, DueDate = today, Assignee = CurrentUser, Title = $"[{TestTag}] due today complete" });
        var cancelledOrder = await SeedWorkOrderAsync(CurrentUser, new WorkOrderSeedSpec { Status = WorkOrderStatus.Cancelled, DueDate = overdue, Title = $"[{TestTag}] overdue cancelled" });

        await Page.GotoAsync("/counter");
        await OpenSearchAsync();

        todayCell = Page.GetByTestId(nameof(WorkOrderSearch.Elements.DueDateCell) + completedOrder.Number);
        overdueCell = Page.GetByTestId(nameof(WorkOrderSearch.Elements.DueDateCell) + cancelledOrder.Number);

        await Expect(todayCell).ToBeAttachedAsync(new LocatorAssertionsToBeAttachedOptions { Timeout = 30_000 });
        await Expect(overdueCell).ToBeAttachedAsync(new LocatorAssertionsToBeAttachedOptions { Timeout = 30_000 });
        await Expect(todayCell).Not.ToHaveClassAsync(new Regex("due-date-today|due-date-overdue"));
        await Expect(overdueCell).Not.ToHaveClassAsync(new Regex("due-date-today|due-date-overdue"));
        await Expect(todayCell).ToContainTextAsync(today.ToString("d", CultureInfo.GetCultureInfo("en-US")));
        await Expect(overdueCell).ToContainTextAsync(overdue.ToString("d", CultureInfo.GetCultureInfo("en-US")));
    }

    [Test, Retry(2)]
    public async Task ShouldShowUrgencyBadgeTextOnSearchList()
    {
        await LoginAsCurrentUser();
        var today = ChurchTimeZone.Today(TimeProvider.System);
        var future = today.AddDays(7);
        var overdue = today.AddDays(-2);

        var overdueOrder = await SeedWorkOrderAsync(CurrentUser, new WorkOrderSeedSpec { DueDate = overdue, Title = $"[{TestTag}] badge overdue" });
        var todayOrder = await SeedWorkOrderAsync(CurrentUser, new WorkOrderSeedSpec { DueDate = today, Title = $"[{TestTag}] badge due today" });
        var futureOrder = await SeedWorkOrderAsync(CurrentUser, new WorkOrderSeedSpec { DueDate = future, Title = $"[{TestTag}] badge on track" });

        await OpenSearchAsync();

        var overdueLocator = Page.GetByTestId(nameof(WorkOrderSearch.Elements.UrgencyBadge) + overdueOrder.Number);
        var todayLocator = Page.GetByTestId(nameof(WorkOrderSearch.Elements.UrgencyBadge) + todayOrder.Number);
        var futureLocator = Page.GetByTestId(nameof(WorkOrderSearch.Elements.UrgencyBadge) + futureOrder.Number);

        await Expect(overdueLocator).ToBeVisibleAsync(new LocatorAssertionsToBeVisibleOptions { Timeout = 30_000 });
        await Expect(todayLocator).ToBeVisibleAsync(new LocatorAssertionsToBeVisibleOptions { Timeout = 30_000 });
        await Expect(futureLocator).ToBeVisibleAsync(new LocatorAssertionsToBeVisibleOptions { Timeout = 30_000 });

        await Expect(overdueLocator).ToHaveTextAsync("Overdue");
        await Expect(todayLocator).ToHaveTextAsync("Due Today");
        await Expect(futureLocator).ToHaveTextAsync("On Track");
    }

    [Test, Retry(2)]
    public async Task ShouldShowNoBadgeWhenNoDueDate()
    {
        await LoginAsCurrentUser();

        var order = await SeedWorkOrderAsync(CurrentUser, new WorkOrderSeedSpec { Title = $"[{TestTag}] badge no due date" });

        await OpenSearchAsync();

        var badgeLocator = Page.GetByTestId(nameof(WorkOrderSearch.Elements.UrgencyBadge) + order.Number);
        await Expect(badgeLocator).Not.ToBeAttachedAsync(new LocatorAssertionsToBeAttachedOptions { Timeout = 30_000 });
    }

    [Test, Retry(2)]
    public async Task ShouldPaintDueDateControlYellowTodayAndRedOverdue()
    {
        await LoginAsCurrentUser();
        var today = ChurchTimeZone.Today(TimeProvider.System);
        var overdue = today.AddDays(-3);

        var todayOrder = await SeedWorkOrderAsync(CurrentUser, new WorkOrderSeedSpec { DueDate = today, Title = $"[{TestTag}] painted due today" });
        var overdueOrder = await SeedWorkOrderAsync(CurrentUser, new WorkOrderSeedSpec { DueDate = overdue, Title = $"[{TestTag}] painted overdue" });

        await OpenSearchAsync();

        var todayCell = Page.GetByTestId(nameof(WorkOrderSearch.Elements.DueDateCell) + todayOrder.Number);
        var overdueCell = Page.GetByTestId(nameof(WorkOrderSearch.Elements.DueDateCell) + overdueOrder.Number);
        await Expect(todayCell).ToBeAttachedAsync(new LocatorAssertionsToBeAttachedOptions { Timeout = 30_000 });
        await Expect(overdueCell).ToBeAttachedAsync(new LocatorAssertionsToBeAttachedOptions { Timeout = 30_000 });
        (await BackgroundColorAsync(todayCell)).ShouldBe(DueTodayBackground);
        (await BackgroundColorAsync(overdueCell)).ShouldBe(OverdueBackground);

        await AssertManageDueDateBackgroundAsync(todayOrder, DueTodayBackground);
        await AssertManageDueDateBackgroundAsync(overdueOrder, OverdueBackground);
    }

    private async Task OpenSearchAsync()
    {
        await Click(nameof(NavMenu.Elements.Search));
        await Page.WaitForURLAsync("**/workorder/search");
        var searchTable = Page.Locator(".grid-data tbody");
        await searchTable.WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Visible, Timeout = 30_000 });
    }

    private async Task AssertManageDueDateBackgroundAsync(WorkOrder order, string expectedBackground)
    {
        await ClickWorkOrderNumberFromSearchPage(order);

        var dueDateInput = Page.GetByTestId(nameof(WorkOrderManage.Elements.DueDate));
        await Expect(dueDateInput).ToBeVisibleAsync(new LocatorAssertionsToBeVisibleOptions { Timeout = 30_000 });
        (await BackgroundColorAsync(dueDateInput)).ShouldBe(expectedBackground);

        await Click(nameof(NavMenu.Elements.Search));
        await Page.WaitForURLAsync("**/workorder/search");
        var searchTable = Page.Locator(".grid-data tbody");
        await searchTable.WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Visible, Timeout = 30_000 });
    }

    private static async Task<string> BackgroundColorAsync(ILocator locator)
    {
        return await locator.EvaluateAsync<string>(
            "element => window.getComputedStyle(element).backgroundColor");
    }
}
