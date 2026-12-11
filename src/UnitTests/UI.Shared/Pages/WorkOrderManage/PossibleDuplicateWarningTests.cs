using Bunit;
using ClearMeasure.Bootcamp.Core.Model;
using ClearMeasure.Bootcamp.Core.Model.StateCommands;
using ClearMeasure.Bootcamp.Core.Services;
using ClearMeasure.Bootcamp.UnitTests.TestSupport;
using Shouldly;
using WorkOrderManagePage = ClearMeasure.Bootcamp.UI.Shared.Pages.WorkOrderManage;

namespace ClearMeasure.Bootcamp.UnitTests.UI.Shared.Pages.WorkOrderManage;

/// <summary>
/// bUnit coverage for the possible-duplicate advisory banner (AIBO-29): it appears with a link
/// when an open work order shares the title, stays hidden otherwise, and never blocks saving.
/// </summary>
[TestFixture]
public class PossibleDuplicateWarningTests
{
    private static readonly TimeSpan AssertionTimeout = TimeSpan.FromSeconds(3);

    [Test]
    public async Task ShouldShowBannerWithLink_WhenOpenWorkOrderHasSameTitle()
    {
        var user = WorkOrderManageSteps.Creator();
        var duplicate = OpenDuplicate(user, "WO-DUP", "Replace organ bulbs");
        var page = NewPage(user).WithPossibleDuplicates(duplicate);
        await using var ctx = page.Build();
        var component = page.Render(ctx);
        await WaitForTitle(component);

        await SetField(component, WorkOrderManagePage.Elements.Title, "replace ORGAN bulbs");

        await component.WaitForAssertionAsync(() =>
        {
            var banner = component.Find(WorkOrderManageSteps.TestId(WorkOrderManagePage.Elements.PossibleDuplicateWarning));
            banner.GetAttribute("role").ShouldBe("status");
            banner.GetAttribute("aria-live").ShouldBe("polite");
            var link = component.Find(WorkOrderManageSteps.TestId(WorkOrderManagePage.Elements.PossibleDuplicateLink));
            link.GetAttribute("href").ShouldBe("/workorder/manage/WO-DUP?mode=Edit");
            banner.TextContent.ShouldContain("Possible duplicate");
            banner.TextContent.ShouldContain("WO-DUP");
            banner.TextContent.ShouldContain("Replace organ bulbs");
            banner.TextContent.ShouldContain(nameof(WorkOrderStatus.Draft));
        }, AssertionTimeout);
    }

    [Test]
    public async Task ShouldStayHidden_WhileTitleIsBelowMinimumLength()
    {
        var user = WorkOrderManageSteps.Creator();
        var page = NewPage(user).WithPossibleDuplicates(OpenDuplicate(user, "WO-DUP", "Replace organ bulbs"));
        await using var ctx = page.Build();
        var component = page.Render(ctx);
        await WaitForTitle(component);

        await SetField(component, WorkOrderManagePage.Elements.Title, "orga");
        await Task.Delay(900);

        page.Bus.PossibleDuplicateQueryHits.ShouldBe(0);
        component.FindAll(WorkOrderManageSteps.TestId(WorkOrderManagePage.Elements.PossibleDuplicateWarning)).ShouldBeEmpty();
    }

    [Test]
    public async Task ShouldStayHidden_WhenThereIsNoMatch()
    {
        var user = WorkOrderManageSteps.Creator();
        var page = NewPage(user);
        await using var ctx = page.Build();
        var component = page.Render(ctx);
        await WaitForTitle(component);

        await SetField(component, WorkOrderManagePage.Elements.Title, "Replace organ bulbs");

        await component.WaitForAssertionAsync(
            () => page.Bus.PossibleDuplicateQueryHits.ShouldBeGreaterThan(0), AssertionTimeout);
        component.FindAll(WorkOrderManageSteps.TestId(WorkOrderManagePage.Elements.PossibleDuplicateWarning)).ShouldBeEmpty();
    }

    [Test]
    public async Task ShouldAllowSaving_WhileBannerIsShown()
    {
        var user = WorkOrderManageSteps.Creator();
        var page = NewPage(user, gate: null)
            .WithPossibleDuplicates(OpenDuplicate(user, "WO-DUP", "Replace organ bulbs"));
        await using var ctx = page.Build();
        var component = page.Render(ctx);
        await WaitForTitle(component);

        await SetField(component, WorkOrderManagePage.Elements.Title, "Replace organ bulbs");
        await component.WaitForAssertionAsync(() =>
            component.Find(WorkOrderManageSteps.TestId(WorkOrderManagePage.Elements.PossibleDuplicateWarning))
                .ShouldNotBeNull(), AssertionTimeout);
        await SetField(component, WorkOrderManagePage.Elements.Description, "The organ is dark.");

        await component.Find($"[data-testid='{WorkOrderManagePage.Elements.CommandButton}Save']").ClickAsync(new());

        await component.WaitForAssertionAsync(() =>
        {
            page.Bus.LastCommand.ShouldBeOfType<SaveDraftCommand>();
        }, AssertionTimeout);
    }

    [Test]
    public async Task ShouldStayHidden_WhenEditingANonDraftWorkOrder()
    {
        var user = WorkOrderManageSteps.Creator();
        var existing = WorkOrderManageSteps.InProgressOwnedBy(user);
        var page = WorkOrderManagePageContext.Create()
            .SignedInAs(user)
            .Editing(existing)
            .WithPossibleDuplicates(OpenDuplicate(user, "WO-DUP", existing.Title!));
        await using var ctx = page.Build();
        var component = page.Render(ctx);
        await WaitForTitle(component);

        await SetField(component, WorkOrderManagePage.Elements.Title, "Completely different title");
        await Task.Delay(900);

        page.Bus.PossibleDuplicateQueryHits.ShouldBe(0);
        component.FindAll(WorkOrderManageSteps.TestId(WorkOrderManagePage.Elements.PossibleDuplicateWarning)).ShouldBeEmpty();
    }

    [Test]
    public async Task ShouldExcludeTheEditedWorkOrder_WhenEditingADraft()
    {
        var user = WorkOrderManageSteps.Creator();
        var existing = WorkOrderBuilder.Create()
            .WithId(Guid.NewGuid())
            .WithNumber("WO-EDITDRAFT")
            .WithTitle("Replace organ bulbs")
            .WithDescription("Desc")
            .WithStatus(WorkOrderStatus.Draft)
            .CreatedBy(user)
            .AssignedTo(user)
            .Build();
        var page = WorkOrderManagePageContext.Create()
            .SignedInAs(user)
            .Editing(existing)
            .WithPossibleDuplicates(OpenDuplicate(user, "WO-DUP", "Replace organ bulbs"));
        await using var ctx = page.Build();
        var component = page.Render(ctx);
        await WaitForTitle(component);

        await SetField(component, WorkOrderManagePage.Elements.Title, "Replace organ bulbs today");

        await component.WaitForAssertionAsync(
            () => page.Bus.LastPossibleDuplicateQuery.ShouldNotBeNull(), AssertionTimeout);
        page.Bus.LastPossibleDuplicateQuery!.ExcludeId.ShouldBe(existing.Id);
    }

    private static WorkOrderManagePageContext NewPage(Employee user, Task? gate = null) =>
        WorkOrderManagePageContext.Create()
            .SignedInAs(user)
            .WhenBusReceives<IStateCommand>(gate)
            .WithNewOrder(o => o.WithTitle("").WithDescription(""));

    private static WorkOrder OpenDuplicate(Employee creator, string number, string title) =>
        WorkOrderBuilder.Create()
            .WithId(Guid.NewGuid())
            .WithNumber(number)
            .WithTitle(title)
            .WithDescription("Desc")
            .WithStatus(WorkOrderStatus.Draft)
            .CreatedBy(creator)
            .Build();

    private static async Task WaitForTitle(IRenderedComponent<WorkOrderManagePage> component) =>
        await component.WaitForAssertionAsync(() =>
            component.Find(WorkOrderManageSteps.TestId(WorkOrderManagePage.Elements.Title)).ShouldNotBeNull());

    private static async Task SetField(
        IRenderedComponent<WorkOrderManagePage> component,
        WorkOrderManagePage.Elements element,
        string value) =>
        await component.Find(WorkOrderManageSteps.TestId(element)).ChangeAsync(new() { Value = value });
}