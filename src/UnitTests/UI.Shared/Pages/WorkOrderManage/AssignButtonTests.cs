using Bunit;
using Shouldly;
using WorkOrderManagePage = ClearMeasure.Bootcamp.UI.Shared.Pages.WorkOrderManage;

namespace ClearMeasure.Bootcamp.UnitTests.UI.Shared.Pages.WorkOrderManage;

[TestFixture]
public class AssignButtonTests
{
    [Test]
    public async Task AssignButton_Should_BeDisabled_WhenNoAssigneeSelected()
    {
        var user = WorkOrderManageSteps.Creator();
        var page = WorkOrderManagePageContext.Create().SignedInAs(user).WithEmployees(WorkOrderManageSteps.Fulfiller());
        await using var ctx = page.Build();
        var component = page.Render(ctx);

        var button = await component.WaitForElementAsync(AssignButtonSelector());

        button.HasAttribute("disabled").ShouldBeTrue();
    }

    [Test]
    public async Task AssignButton_Should_BeEnabled_WhenAssigneeSelected()
    {
        var user = WorkOrderManageSteps.Creator();
        var assignee = WorkOrderManageSteps.Fulfiller();
        var page = WorkOrderManagePageContext.Create().SignedInAs(user).WithEmployees(assignee);
        await using var ctx = page.Build();
        var component = page.Render(ctx);
        var select = await component.WaitForElementAsync(WorkOrderManageSteps.TestId(WorkOrderManagePage.Elements.Assignee));
        await select.ChangeAsync(new() { Value = assignee.UserName });

        await component.WaitForAssertionAsync(() =>
            component.Find(AssignButtonSelector()).HasAttribute("disabled").ShouldBeFalse());
    }

    private static string AssignButtonSelector() => "[data-testid='CommandButtonAssign']";
}
