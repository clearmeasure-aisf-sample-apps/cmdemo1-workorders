using Bunit;
using ClearMeasure.Bootcamp.Core.FeatureFlags;
using ClearMeasure.Bootcamp.Core.Queries;
using ClearMeasure.Bootcamp.UI.Shared.Components;
using ClearMeasure.Bootcamp.UI.Shared.Models;
using ClearMeasure.Bootcamp.UI.Shared.Services;
using ClearMeasure.Bootcamp.UnitTests.UI.Shared.Pages;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;

namespace ClearMeasure.Bootcamp.UnitTests.UI.Shared.Components;

[TestFixture]
public class WorkOrderSummaryCardsTests
{
    [Test]
    public async Task ShouldRenderCardsWithCountsAndNotes()
    {
        await using var ctx = new BunitContext();
        ctx.Services.AddSingleton<IFeatureFlags>(new StubFeatureFlags());
        var summary = new WorkOrderSearchSummary
        {
            OpenCount = 24,
            OpenedLast7Days = 3,
            AssignedToMeCount = 2,
            AssignedToMeDueToday = 1,
            OverdueCount = 3,
            DueThisWeekCount = 5,
            WaitingOnVendorCount = 2,
            CompletedLast30Days = 41,
            AverageDaysToClose = 2.44
        };

        var component = ctx.Render<WorkOrderSummaryCards>(p => p.Add(c => c.Summary, summary));

        var cards = component.FindAll("button.summary-card");
        cards.Count.ShouldBe(6);
        Text(component, "SummaryCardOpen").ShouldBe("Open work orders 24 +3 this week");
        Text(component, "SummaryCardAssignedToMe").ShouldBe("Assigned to me 2 1 due today");
        Text(component, "SummaryCardOverdue").ShouldBe("Overdue 3 Needs attention");
        Text(component, "SummaryCardDueThisWeek").ShouldBe("Due this week 5 Includes today");
        Text(component, "SummaryCardWaitingOnVendor").ShouldBe("Waiting on vendor 2 Vendor requested");
        Text(component, "SummaryCardCompleted").ShouldBe("Completed (30 days) 41 Avg. 2.4 days to close");
    }

    [Test]
    public async Task ShouldHideWaitingOnVendorCard_WhenFlagDisabled()
    {
        await using var ctx = new BunitContext();
        ctx.Services.AddSingleton<IFeatureFlags>(
            new StubFeatureFlags().With(FeatureFlagNames.WaitingOnVendor, false));

        var component = ctx.Render<WorkOrderSummaryCards>(p => p
            .Add(c => c.Summary, new WorkOrderSearchSummary { WaitingOnVendorCount = 3 }));

        component.FindAll("[data-testid='SummaryCardWaitingOnVendor']").Count.ShouldBe(0);
        component.FindAll("button.summary-card").Count.ShouldBe(5);
    }

    [Test]
    public async Task ShouldRenderDashesAndNoAverage_WhenSummaryMissing()
    {
        await using var ctx = new BunitContext();
        ctx.Services.AddSingleton<IFeatureFlags>(new StubFeatureFlags());

        var component = ctx.Render<WorkOrderSummaryCards>();

        component.FindAll(".summary-card-value").ShouldAllBe(v => v.TextContent == "–");
        Text(component, "SummaryCardCompleted")
            .ShouldBe("Completed (30 days) – loading No recent closures Show these work orders");
    }

    [Test]
    public async Task ShouldRaiseCardSelected_WhenCardClicked()
    {
        await using var ctx = new BunitContext();
        ctx.Services.AddSingleton<IFeatureFlags>(new StubFeatureFlags());
        SummaryCard? selected = null;
        var component = ctx.Render<WorkOrderSummaryCards>(p => p
            .Add(c => c.Summary, new WorkOrderSearchSummary())
            .Add(c => c.OnCardSelected, card => selected = card));

        await component.Find("[data-testid='SummaryCardCompleted']").ClickAsync(new());

        selected.ShouldBe(SummaryCard.Completed);
        component.Find("[data-testid='SummaryCardOverdue']").GetAttribute("aria-label")!.ShouldContain("Overdue: 0");
    }

    [Test]
    public async Task ShouldRenderLinks_WhenLinkToSearch()
    {
        await using var ctx = new BunitContext();
        ctx.Services.AddSingleton<IFeatureFlags>(new StubFeatureFlags());

        var component = ctx.Render<WorkOrderSummaryCards>(p => p
            .Add(c => c.Summary, new WorkOrderSearchSummary())
            .Add(c => c.LinkToSearch, true));

        component.FindAll("a.summary-card").Count.ShouldBe(6);
        component.FindAll("button.summary-card").Count.ShouldBe(0);
        component.Find("[data-testid='SummaryCardAssignedToMe']").GetAttribute("href")
            .ShouldBe("workorder/search?AssignedToMe=true&OpenOnly=true");
        Href(component, "SummaryCardOpen").ShouldBe(WorkOrderSearchUrlState.ForCard(SummaryCard.Open).ToRelativeUri());
        Href(component, "SummaryCardAssignedToMe").ShouldBe(WorkOrderSearchUrlState.ForCard(SummaryCard.AssignedToMe).ToRelativeUri());
        Href(component, "SummaryCardOverdue").ShouldBe(WorkOrderSearchUrlState.ForCard(SummaryCard.Overdue).ToRelativeUri());
        Href(component, "SummaryCardDueThisWeek").ShouldBe(WorkOrderSearchUrlState.ForCard(SummaryCard.DueThisWeek).ToRelativeUri());
        Href(component, "SummaryCardWaitingOnVendor").ShouldBe(WorkOrderSearchUrlState.ForCard(SummaryCard.WaitingOnVendor).ToRelativeUri());
        Href(component, "SummaryCardCompleted").ShouldBe(WorkOrderSearchUrlState.ForCard(SummaryCard.Completed).ToRelativeUri());
    }

    private static string? Href(IRenderedComponent<WorkOrderSummaryCards> component, string testId) =>
        component.Find($"[data-testid='{testId}']").GetAttribute("href");

    private static string Text(IRenderedComponent<WorkOrderSummaryCards> component, string testId) =>
        System.Text.RegularExpressions.Regex.Replace(component.Find($"[data-testid='{testId}']").TextContent, @"\s+", " ").Trim();
}
