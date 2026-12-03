using Bunit;
using ClearMeasure.Bootcamp.Core.FeatureFlags;
using ClearMeasure.Bootcamp.Core.Model;
using Shouldly;
using WorkOrderManagePage = ClearMeasure.Bootcamp.UI.Shared.Pages.WorkOrderManage;

namespace ClearMeasure.Bootcamp.UnitTests.UI.Shared.Pages.WorkOrderManage;

[TestFixture]
public class AssigneePickerAbTests
{
    [Test]
    public async Task AssigneePicker_Should_ListAllEmployees_WithoutSuggested_When_FlagIsOff()
    {
        var user = WorkOrderManageSteps.DistinctFulfiller("fulfiller-1");
        var page = NewPage(user, flagEnabled: false);

        var options = await RenderAssigneeOptionsAsync(page);

        options.Select(option => option.GetAttribute("value")).ShouldBe(
            new[] { "", "viewer-1", "fulfiller-1", "fulfiller-2", "fulfiller-3" });
        options.ShouldAllBe(option => !option.TextContent.Contains("suggested"));
    }

    [Test]
    public async Task AssigneePicker_Should_ListAllEmployees_WithoutSuggested_When_VariantIsA()
    {
        var user = WorkOrderManageSteps.Creator("jpalermo");
        var page = NewPage(user, flagEnabled: true);

        var options = await RenderAssigneeOptionsAsync(page);

        options.Select(option => option.GetAttribute("value")).ShouldBe(
            new[] { "", "viewer-1", "jpalermo", "fulfiller-2", "fulfiller-3" });
        options.ShouldAllBe(option => !option.TextContent.Contains("suggested"));
    }

    [Test]
    public async Task AssigneePicker_Should_ListOnlyFulfillers_ByWorkload_When_VariantIsB()
    {
        var user = WorkOrderManageSteps.DistinctFulfiller("fulfiller-1");
        var page = NewPage(user, flagEnabled: true)
            .WithOpenWorkload("fulfiller-2", 5)
            .WithOpenWorkload("fulfiller-3", 1);

        var options = await RenderAssigneeOptionsAsync(page);

        options.Select(option => option.GetAttribute("value")).ShouldBe(
            new[] { "fulfiller-1", "fulfiller-3", "fulfiller-2" });
    }

    [Test]
    public async Task AssigneePicker_Should_MarkFirstOptionSuggested_When_VariantIsB()
    {
        var user = WorkOrderManageSteps.DistinctFulfiller("fulfiller-1");
        var page = NewPage(user, flagEnabled: true);

        var options = await RenderAssigneeOptionsAsync(page);

        options[0].TextContent.ShouldBe("fulfiller-1 Ful (suggested)");
        options.Select(option => option.TextContent.Contains("suggested")).ShouldBe(
            new[] { true, false, false });
    }

    private static WorkOrderManagePageContext NewPage(Employee user, bool flagEnabled) =>
        WorkOrderManagePageContext.Create()
            .SignedInAs(user)
            .WithEmployees(WorkOrderManageSteps.NonFulfillingViewer("viewer-1"), user,
                WorkOrderManageSteps.DistinctFulfiller("fulfiller-2"), WorkOrderManageSteps.DistinctFulfiller("fulfiller-3"))
            .WithFeatureFlags(new StubFeatureFlags().With(FeatureFlagNames.AbAssignPicker, flagEnabled));

    private static async Task<AngleSharp.Dom.IElement[]> RenderAssigneeOptionsAsync(WorkOrderManagePageContext page)
    {
        await using var ctx = page.Build();
        var component = page.Render(ctx);

        var select = await component.WaitForElementAsync(WorkOrderManageSteps.TestId(WorkOrderManagePage.Elements.Assignee));
        await component.WaitForAssertionAsync(() =>
        {
            var options = select.QuerySelectorAll("option").ToArray();
            options.ShouldNotBeEmpty();
        });

        return select.QuerySelectorAll("option").ToArray();
    }
}
