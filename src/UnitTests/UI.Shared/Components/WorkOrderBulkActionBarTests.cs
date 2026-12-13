using Bunit;
using ClearMeasure.Bootcamp.Core.Model;
using ClearMeasure.Bootcamp.UI.Shared.Components;
using ClearMeasure.Bootcamp.UI.Shared.Pages;
using Microsoft.AspNetCore.Components.Web;
using Shouldly;

namespace ClearMeasure.Bootcamp.UnitTests.UI.Shared.Components;

[TestFixture]
public class WorkOrderBulkActionBarTests
{
    [Test]
    public void SelectedCount_HasStatusRoleAndExactText()
    {
        using var ctx = new BunitContext();
        var component = ctx.Render<WorkOrderBulkActionBar>(p => p
            .Add(c => c.SelectedCount, 3));

        var count = component.Find("[data-testid='BulkSelectedCount']");
        count.GetAttribute("role").ShouldBe("status");
        count.TextContent.ShouldBe("3 selected");
    }

    [Test]
    public void ApplyButton_HasDescriptiveAriaLabelAndVisibleTextApply()
    {
        using var ctx = new BunitContext();
        var component = ctx.Render<WorkOrderBulkActionBar>(p => p
            .Add(c => c.SelectedCount, 1));

        var apply = component.Find("[data-testid='BulkChangeStatusButton']");
        apply.GetAttribute("aria-label").ShouldBe("Apply status change to selected");
        apply.TextContent.ShouldBe("Apply");
    }

    [Test]
    public void AssignButton_HasDescriptiveAriaLabelAndVisibleTextAssign()
    {
        using var ctx = new BunitContext();
        var component = ctx.Render<WorkOrderBulkActionBar>(p => p
            .Add(c => c.SelectedCount, 1));

        var assign = component.Find("[data-testid='BulkAssignButton']");
        assign.GetAttribute("aria-label").ShouldBe("Assign selected work orders");
        assign.TextContent.ShouldBe("Assign");
    }

    [Test]
    public async Task ShouldRaiseAssignAndChangeStatusWithChosenValues()
    {
        await using var ctx = new BunitContext();
        string? assigned = null;
        string? verb = null;
        var component = ctx.Render<WorkOrderBulkActionBar>(p => p
            .Add(c => c.SelectedCount, 2)
            .Add(c => c.UserOptions, [new SelectListItem("gwillie", "Groundskeeper Willie")])
            .Add(c => c.StatusOptions, ["Begin", "Cancel"])
            .Add(c => c.OnAssign, value => assigned = value)
            .Add(c => c.OnChangeStatus, value => verb = value));

        component.Find("[data-testid='BulkSelectedCount']").TextContent.ShouldBe("2 selected");
        component.Find("[data-testid='BulkAssignButton']").HasAttribute("disabled").ShouldBeTrue();
        await component.Find("[data-testid='BulkAssignSelect']").ChangeAsync(new() { Value = "gwillie" });
        await component.Find("[data-testid='BulkAssignButton']").ClickAsync(new());
        await component.Find("[data-testid='BulkChangeStatusSelect']").ChangeAsync(new() { Value = "Cancel" });
        await component.Find("[data-testid='BulkChangeStatusButton']").ClickAsync(new());

        assigned.ShouldBe("gwillie");
        verb.ShouldBe("Cancel");
        component.FindAll("[data-testid='BulkChangeStatusSelect'] option").Select(o => o.TextContent)
            .ShouldBe(["Change status…", "Begin", "Cancel"]);
    }

    [Test]
    public async Task PrioritySelect_OffersPriorities_AndRaisesSetPriorityWithChosenValue()
    {
        await using var ctx = new BunitContext();
        WorkOrderPriority? set = null;
        var component = ctx.Render<WorkOrderBulkActionBar>(p => p
            .Add(c => c.SelectedCount, 2)
            .Add(c => c.PriorityOptions, [.. Enum.GetNames<WorkOrderPriority>()])
            .Add(c => c.OnSetPriority, value => set = value));

        var select = component.Find("[data-testid='BulkPrioritySelect']");
        var apply = component.Find("[data-testid='BulkPriorityButton']");
        component.FindAll("[data-testid='BulkPrioritySelect'] option").Select(o => o.TextContent)
            .ShouldBe(["Set priority…", "Low", "Medium", "High"]);
        apply.HasAttribute("disabled").ShouldBeTrue();

        await select.ChangeAsync(new() { Value = "High" });
        apply.HasAttribute("disabled").ShouldBeFalse();
        await apply.ClickAsync(new());

        set.ShouldBe(WorkOrderPriority.High);
    }

    [Test]
    public async Task MoreMenu_ExportsClearsAndClosesOnEscape()
    {
        await using var ctx = new BunitContext();
        var exported = false;
        var cleared = false;
        var component = ctx.Render<WorkOrderBulkActionBar>(p => p
            .Add(c => c.SelectedCount, 1)
            .Add(c => c.OnExportSelected, () => exported = true)
            .Add(c => c.OnClearSelection, () => cleared = true));
        var more = "[data-testid='BulkMoreButton']";

        await component.Find(more).ClickAsync(new());
        component.Find(".bulk-menu").HasAttribute("hidden").ShouldBeFalse();
        await component.Find("[data-testid='BulkExportSelected']").ClickAsync(new());
        await component.Find(more).ClickAsync(new());
        await component.Find("[data-testid='BulkClearSelection']").ClickAsync(new());
        await component.Find(more).ClickAsync(new());
        await component.Find(".bulk-bar").KeyDownAsync(new KeyboardEventArgs { Key = "Escape" });

        exported.ShouldBeTrue();
        cleared.ShouldBeTrue();
        component.Find(".bulk-menu").HasAttribute("hidden").ShouldBeTrue();
        component.Find(more).GetAttribute("aria-expanded").ShouldBe("false");
        ctx.JSInterop.VerifyFocusAsyncInvoke();
    }
}
