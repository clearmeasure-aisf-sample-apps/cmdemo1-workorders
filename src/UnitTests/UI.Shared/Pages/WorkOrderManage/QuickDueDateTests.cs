using System.Globalization;
using Bunit;
using Microsoft.Extensions.DependencyInjection;
using ClearMeasure.Bootcamp.Core.Model;
using ClearMeasure.Bootcamp.Core.Model.StateCommands;
using ClearMeasure.Bootcamp.Core.Services;
using ClearMeasure.Bootcamp.UI.Shared.Pages;
using ClearMeasure.Bootcamp.UnitTests.TestSupport;
using Shouldly;
using IStateCommand = ClearMeasure.Bootcamp.Core.Services.IStateCommand;
using WorkOrderManagePage = ClearMeasure.Bootcamp.UI.Shared.Pages.WorkOrderManage;

namespace ClearMeasure.Bootcamp.UnitTests.UI.Shared.Pages.WorkOrderManage;

[TestFixture]
public class QuickDueDateTests
{
    [Test]
    public async Task ShouldRenderTheQuickButtons_WhenTheFormIsEditable()
    {
        var page = NewPage(WorkOrderManageSteps.Creator());
        await using var ctx = page.Build();
        var component = page.Render(ctx);
        await WaitForLoad(component);

        component.Find(WorkOrderManageSteps.TestId(WorkOrderManagePage.Elements.DueDateQuickToday)).ShouldNotBeNull();
        component.Find(WorkOrderManageSteps.TestId(WorkOrderManagePage.Elements.DueDateQuickTomorrow)).ShouldNotBeNull();
        component.Find(WorkOrderManageSteps.TestId(WorkOrderManagePage.Elements.DueDateQuickNextWeek)).ShouldNotBeNull();
        component.Find(WorkOrderManageSteps.TestId(WorkOrderManagePage.Elements.DueDateQuickClear)).ShouldNotBeNull();
    }

    [Test]
    public async Task ShouldNotRenderTheQuickButtons_WhenTheFormIsReadOnly()
    {
        var user = WorkOrderManageSteps.Creator();
        var completed = WorkOrderBuilder.Create()
            .WithId(Guid.NewGuid()).WithNumber("WO-DONE").WithTitle("Done").WithDescription("Desc")
            .WithStatus(WorkOrderStatus.Complete).CreatedBy(user).Build();
        var page = WorkOrderManagePageContext.Create()
            .SignedInAs(user).Editing(completed).WhenBusReceives<IStateCommand>();
        await using var ctx = page.Build();
        var component = page.Render(ctx);
        await component.WaitForAssertionAsync(() =>
            component.Find(WorkOrderManageSteps.TestId(WorkOrderManagePage.Elements.ReadOnlyMessage)).ShouldNotBeNull());

        component.FindAll(WorkOrderManageSteps.TestId(WorkOrderManagePage.Elements.DueDateQuickToday)).Count.ShouldBe(0);
        component.FindAll(WorkOrderManageSteps.TestId(WorkOrderManagePage.Elements.DueDateQuickTomorrow)).Count.ShouldBe(0);
        component.FindAll(WorkOrderManageSteps.TestId(WorkOrderManagePage.Elements.DueDateQuickNextWeek)).Count.ShouldBe(0);
        component.FindAll(WorkOrderManageSteps.TestId(WorkOrderManagePage.Elements.DueDateQuickClear)).Count.ShouldBe(0);
    }

    [Test]
    public async Task ShouldSetTheDueDateAndAnnounceIt_WhenTodayIsClicked()
    {
        var today = new DateOnly(2026, 3, 10);
        var page = NewPage(WorkOrderManageSteps.Creator()).WithClock(ChurchClock.NoonUtcOn(2026, 3, 10));
        await using var ctx = page.Build();
        var component = page.Render(ctx);
        await WaitForLoad(component);

        await component.Find(WorkOrderManageSteps.TestId(WorkOrderManagePage.Elements.DueDateQuickToday))
            .ClickAsync(new());

        await component.WaitForAssertionAsync(() =>
        {
            component.Find(WorkOrderManageSteps.TestId(WorkOrderManagePage.Elements.DueDate))
                .GetAttribute("value").ShouldBe(today.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
            component.Find(WorkOrderManageSteps.TestId(WorkOrderManagePage.Elements.DueDateQuickAnnouncement))
                .TextContent.ShouldContain("Due date set to");
        });
    }

    [Test]
    public async Task ShouldSetTomorrowAndPlusWeek_WhenTheirButtonsAreClicked()
    {
        var page = NewPage(WorkOrderManageSteps.Creator()).WithClock(ChurchClock.NoonUtcOn(2026, 3, 10));
        await using var ctx = page.Build();
        var component = page.Render(ctx);
        await WaitForLoad(component);

        await component.Find(WorkOrderManageSteps.TestId(WorkOrderManagePage.Elements.DueDateQuickTomorrow))
            .ClickAsync(new());
        await component.WaitForAssertionAsync(() =>
            component.Find(WorkOrderManageSteps.TestId(WorkOrderManagePage.Elements.DueDate))
                .GetAttribute("value").ShouldBe("2026-03-11"));

        await component.Find(WorkOrderManageSteps.TestId(WorkOrderManagePage.Elements.DueDateQuickNextWeek))
            .ClickAsync(new());
        await component.WaitForAssertionAsync(() =>
            component.Find(WorkOrderManageSteps.TestId(WorkOrderManagePage.Elements.DueDate))
                .GetAttribute("value").ShouldBe("2026-03-17"));
    }

    [Test]
    public async Task ShouldClearTheDueDate_WhenClearIsClicked()
    {
        var page = NewPage(WorkOrderManageSteps.Creator()).WithClock(ChurchClock.NoonUtcOn(2026, 3, 10));
        await using var ctx = page.Build();
        var component = page.Render(ctx);
        await WaitForLoad(component);

        await component.Find(WorkOrderManageSteps.TestId(WorkOrderManagePage.Elements.DueDateQuickToday))
            .ClickAsync(new());
        await component.Find(WorkOrderManageSteps.TestId(WorkOrderManagePage.Elements.DueDateQuickClear))
            .ClickAsync(new());

        await component.WaitForAssertionAsync(() =>
        {
            component.Find(WorkOrderManageSteps.TestId(WorkOrderManagePage.Elements.DueDate))
                .GetAttribute("value").ShouldBe("");
            component.Find(WorkOrderManageSteps.TestId(WorkOrderManagePage.Elements.DueDateQuickAnnouncement))
                .TextContent.ShouldContain("Due date cleared");
        });
    }

    [Test]
    public async Task ShouldSaveTheQuickSetDueDate_WhenSaveIsClicked()
    {
        var page = NewPage(WorkOrderManageSteps.Creator())
            .WithClock(ChurchClock.NoonUtcOn(2026, 3, 10))
            .WhenBusReceives<IStateCommand>();
        await using var ctx = page.Build();
        var navigation = ctx.Services.GetRequiredService<Microsoft.AspNetCore.Components.NavigationManager>();
        var component = page.Render(ctx);
        await WaitForLoad(component);
        await component.Find(WorkOrderManageSteps.TestId(WorkOrderManagePage.Elements.Title))
            .ChangeAsync(new() { Value = "Quick due date" });
        await component.Find(WorkOrderManageSteps.TestId(WorkOrderManagePage.Elements.Description))
            .ChangeAsync(new() { Value = "Quick due date description" });

        await component.Find(WorkOrderManageSteps.TestId(WorkOrderManagePage.Elements.DueDateQuickToday))
            .ClickAsync(new());
        await component.Find(CommandButton("Save")).ClickAsync(new());

        await component.WaitForAssertionAsync(() =>
        {
            var command = page.Bus.LastCommand.ShouldBeOfType<SaveDraftCommand>();
            command.WorkOrder.DueDate.ShouldBe(new DateOnly(2026, 3, 10));
            command.PreviousDueDate.ShouldBeNull();
            navigation.Uri.ShouldContain("/workorder/search");
        });
    }

    private static WorkOrderManagePageContext NewPage(Employee user) =>
        WorkOrderManagePageContext.Create()
            .SignedInAs(user)
            .WithNewOrder(o => o.WithTitle("").WithDescription("").WithNumber("WO-QUICK"));

    private static async Task WaitForLoad(IRenderedComponent<WorkOrderManagePage> component) =>
        await component.WaitForAssertionAsync(() =>
            component.Find(WorkOrderManageSteps.TestId(WorkOrderManagePage.Elements.Title)).ShouldNotBeNull());

    private static string CommandButton(string name) =>
        $"[data-testid='{WorkOrderManagePage.Elements.CommandButton}{name}']";
}