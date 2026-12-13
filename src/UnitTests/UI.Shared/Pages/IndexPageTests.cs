using Bunit;
using Bunit.TestDoubles;
using ClearMeasure.Bootcamp.Core;
using ClearMeasure.Bootcamp.Core.Model;
using ClearMeasure.Bootcamp.Core.Model.StateCommands;
using ClearMeasure.Bootcamp.Core.Services;
using ClearMeasure.Bootcamp.UnitTests.TestSupport;
using ClearMeasure.Bootcamp.UnitTests.UI.Client.Authentication;
using ClearMeasure.Bootcamp.UI.Shared.Components;
using ClearMeasure.Bootcamp.UI.Shared.Models;
using ClearMeasure.Bootcamp.UI.Shared.Services;
using ClearMeasure.Bootcamp.UI.Shared.Pages;
using Microsoft.Extensions.DependencyInjection;
using Palermo.BlazorMvc;
using Shouldly;
using IndexPage = ClearMeasure.Bootcamp.UI.Shared.Pages.Index;

namespace ClearMeasure.Bootcamp.UnitTests.UI.Shared.Pages;

[TestFixture]
public class IndexPageTests
{
    private static BunitContext CreateContext(StubBus bus, Employee? user, bool signedIn = true)
    {
        var ctx = new BunitContext();
        ctx.Services.AddSingleton<IUiBus>(new StubUiBus());
        ctx.Services.AddSingleton<IBus>(bus);
        ctx.Services.AddSingleton<IUserSession>(new StubUserSession(signedIn ? user : null));
        ctx.Services.AddSingleton<IFeatureFlags>(new StubFeatureFlags());
        var auth = ctx.AddAuthorization();
        if (signedIn)
        {
            auth.SetAuthorized("tlovejoy");
        }

        return ctx;
    }

    private static Employee User(bool canCreate)
    {
        var user = new Employee("tlovejoy", "Timothy", "Lovejoy", "tl@example.com");
        user.AddRole(new Role("r", canCreate, false));
        return user;
    }

    private static string TestId(IndexPage.Elements element, string suffix = "") =>
        $"[data-testid='{element}{suffix}']";

    [Test]
    public async Task ShouldDisplayHomeTagline()
    {
        await using var ctx = CreateContext(new StubBus(), User(true));

        var component = ctx.Render<IndexPage>();

        var tagline = component.Find(TestId(IndexPage.Elements.HomeTagline));
        tagline.TextContent.ShouldBe("Work orders, made simple.");
    }

    [TestCase(true)]
    [TestCase(false)]
    public async Task ShouldDisplayHelpLineAfterHeader(bool signedIn)
    {
        await using var ctx = CreateContext(new StubBus(), User(true), signedIn);

        var component = ctx.Render<IndexPage>();

        var helpLine = component.Find(TestId(IndexPage.Elements.HomeHelpLine));
        helpLine.TextContent.ShouldBe("Need help? Ask your administrator.");
        helpLine.PreviousElementSibling!.ClassList.ShouldContain("page-header");
        helpLine.PreviousElementSibling.QuerySelector(TestId(IndexPage.Elements.HomeTagline)).ShouldNotBeNull();
    }

    [Test]
    public async Task ShouldRenderTooltipWithExactTitleOnHomeHeading()
    {
        await using var ctx = CreateContext(new StubBus(), User(true));

        var component = ctx.Render<IndexPage>();

        var heading = component.Find(TestId(IndexPage.Elements.HomeHeadingTooltip));
        heading.GetAttribute("title").ShouldBe("Work order home");
        heading.TextContent.ShouldBe(".NET AI Bootcamp");
    }

    [Test]
    public async Task ShouldRenderPageHeaderKpiAndStatusCards()
    {
        await using var ctx = CreateContext(new StubBus(), User(true));

        var component = ctx.Render<IndexPage>();

        component.FindComponents<PageHeader>().Count.ShouldBe(1);
        component.FindComponents<WorkOrderSummaryCards>().Count.ShouldBe(1);
        component.FindComponents<KpiCard>().Count.ShouldBe(11);
    }

    [Test]
    public async Task ShouldNotRenderHeroIllustrationOrQuotes()
    {
        await using var ctx = CreateContext(new StubBus(), User(true));

        var component = ctx.Render<IndexPage>();

        component.FindAll(".church-hero, .church-illustration, .lovejoy-quote, .info-card").Count.ShouldBe(0);
        component.FindAll("[data-testid='GreetingBanner']").Count.ShouldBe(0);
    }

    [Test]
    public async Task ShouldSendSearchSummaryForSignedInUser_AndLinkCards()
    {
        var bus = new StubBus { Summary = new() { AssignedToMeCount = 4, DueThisWeekCount = 5 } };
        await using var ctx = CreateContext(bus, User(true));

        var component = ctx.Render<IndexPage>();

        bus.LastSummaryUserName.ShouldBe("tlovejoy");
        component.Find("[data-testid='SummaryCardAssignedToMe'] .summary-card-value").TextContent.ShouldBe("4");
        component.Find("[data-testid='SummaryCardDueThisWeek'] .summary-card-value").TextContent.ShouldBe("5");
        component.Find("[data-testid='SummaryCardDueThisWeek']").GetAttribute("href")
            .ShouldBe("workorder/search?DueThisWeekOnly=true");
        foreach (var card in Enum.GetValues<SummaryCard>())
        {
            component.Find($"[data-testid='SummaryCard{card}']").GetAttribute("href")
                .ShouldBe(WorkOrderSearchUrlState.ForCard(card).ToRelativeUri());
        }
    }

    [Test]
    public async Task ShouldRenderStatusCards_WithCountsAndSearchLinks()
    {
        var bus = new StubBus { StatusCounts = new Dictionary<string, int> { ["Draft"] = 3, ["Complete"] = 8 } };
        await using var ctx = CreateContext(bus, User(true));

        var component = ctx.Render<IndexPage>();

        component.Find(TestId(IndexPage.Elements.StatusDashboard)).GetAttribute("aria-label")
            .ShouldBe("Work orders by status");
        component.Find(TestId(IndexPage.Elements.StatusCardCount, "Draft")).TextContent.ShouldBe("3");
        component.Find(TestId(IndexPage.Elements.StatusCardCount, "Assigned")).TextContent.ShouldBe("0");
        component.Find(TestId(IndexPage.Elements.StatusCard, "Draft")).GetAttribute("href")
            .ShouldBe("workorder/search?Status=Draft");
        component.Find(TestId(IndexPage.Elements.StatusCard, "Cancelled")).ClassList
            .ShouldContain("summary-card--status-cancelled");
    }

    [Test]
    public async Task ShouldListRecentActivity()
    {
        var completed = WorkOrderBuilder.Create().WithNumber("ABC1234").WithTitle("Fix the organ")
            .WithStatus(WorkOrderStatus.Complete).CreatedAt(new DateTime(2026, 10, 1, 12, 0, 0))
            .CompletedAt(new DateTime(2026, 10, 14, 3, 0, 0)).Build();
        var created = WorkOrderBuilder.Create().WithNumber("DEF5678").WithTitle("Paint the hall")
            .WithStatus(WorkOrderStatus.Draft).CreatedAt(new DateTime(2026, 10, 2, 18, 0, 0)).Build();
        var bus = new StubBus { RecentWorkOrders = [completed, created] };
        await using var ctx = CreateContext(bus, User(true));

        var component = ctx.Render<IndexPage>();

        var items = component.FindAll($"{TestId(IndexPage.Elements.RecentActivity)} li");
        items.Count.ShouldBe(2);
        var link = component.Find(TestId(IndexPage.Elements.RecentActivityLink, "ABC1234"));
        link.GetAttribute("href").ShouldBe("/workorder/manage/ABC1234?mode=Edit");
        link.TextContent.ShouldBe("WO-ABC1234");
        var item = component.Find(TestId(IndexPage.Elements.RecentActivityItem, "ABC1234"));
        item.QuerySelector(".activity-title")!.TextContent.ShouldBe("Fix the organ");
        item.QuerySelector(".activity-meta")!.TextContent.ShouldBe("Completed Oct 13, 2026 · Complete");
        component.Find($"{TestId(IndexPage.Elements.RecentActivityItem, "DEF5678")} .activity-meta").TextContent
            .ShouldBe("Created Oct 2, 2026 · Draft");
        component.FindAll(TestId(IndexPage.Elements.RecentActivityEmpty)).Count.ShouldBe(0);
    }

    [Test]
    public async Task ShouldNameRecentActivityListForScreenReaders()
    {
        var order = new WorkOrder
        {
            Number = "ABC1234",
            Title = "Fix the organ",
            Status = WorkOrderStatus.Draft,
            CreatedDate = new DateTime(2026, 10, 2, 18, 0, 0)
        };
        var bus = new StubBus { RecentWorkOrders = [order] };
        await using var ctx = CreateContext(bus, User(true));

        var component = ctx.Render<IndexPage>();

        component.Find("ol.activity-list").GetAttribute("aria-label")
            .ShouldBe("Recently updated work orders");
    }

    [TestCase("Fix the organ", "WO-ABC1234: Fix the organ")]
    [TestCase(null, "WO-ABC1234")]
    [TestCase("", "WO-ABC1234")]
    [TestCase("   ", "WO-ABC1234")]
    public async Task ShouldExposeRecentActivityLinkAccessibleName(string? title, string expectedAriaLabel)
    {
        var order = new WorkOrder
        {
            Number = "ABC1234",
            Title = title,
            Status = WorkOrderStatus.Complete,
            CreatedDate = new DateTime(2026, 10, 1, 12, 0, 0),
            CompletedDate = new DateTime(2026, 10, 14, 3, 0, 0)
        };
        var bus = new StubBus { RecentWorkOrders = [order] };
        await using var ctx = CreateContext(bus, User(true));

        var component = ctx.Render<IndexPage>();

        var link = component.Find(TestId(IndexPage.Elements.RecentActivityLink, "ABC1234"));
        var linkAriaLabel = link.GetAttribute("aria-label");
        linkAriaLabel.ShouldNotBeNull();
        linkAriaLabel.ShouldStartWith(link.TextContent);
        linkAriaLabel.ShouldNotEndWith(": ");
        linkAriaLabel.ShouldBe(expectedAriaLabel);
    }

    [Test]
    public async Task ShouldShowEmptyRecentActivity()
    {
        await using var ctx = CreateContext(new StubBus(), User(true));

        var component = ctx.Render<IndexPage>();

        component.Find(TestId(IndexPage.Elements.RecentActivityEmpty)).TextContent
            .ShouldBe("No work order activity yet.");
        component.FindAll($"{TestId(IndexPage.Elements.RecentActivity)} li").Count.ShouldBe(0);
    }

    [Test]
    public async Task ShouldAnnounceEmptyRecentActivityWithRoleStatus()
    {
        await using var ctx = CreateContext(new StubBus(), User(true));

        var component = ctx.Render<IndexPage>();

        component.Find(TestId(IndexPage.Elements.RecentActivityEmpty)).GetAttribute("role").ShouldBe("status");
    }

    [Test]
    public async Task ShouldShowNewWorkOrder_WhenUserCanCreate()
    {
        await using var ctx = CreateContext(new StubBus(), User(true));

        var component = ctx.Render<IndexPage>();

        component.FindAll($".page-actions {TestId(IndexPage.Elements.QuickLinkNewWorkOrder)}").Count.ShouldBe(1);
        AssertCommonQuickLinks(component);
    }

    [Test]
    public async Task ShouldHideNewWorkOrder_WhenUserCannotCreate()
    {
        await using var ctx = CreateContext(new StubBus(), User(false));

        var component = ctx.Render<IndexPage>();

        component.FindAll($".page-actions {TestId(IndexPage.Elements.QuickLinkNewWorkOrder)}").Count.ShouldBe(0);
        AssertCommonQuickLinks(component);
    }

    private static void AssertCommonQuickLinks(IRenderedComponent<IndexPage> component)
    {
        var workOrders = component.Find(TestId(IndexPage.Elements.QuickLinkWorkOrders));
        workOrders.GetAttribute("href").ShouldBe("workorder/search");
        var workOrdersAriaLabel = workOrders.GetAttribute("aria-label");
        workOrdersAriaLabel.ShouldNotBeNull();
        workOrdersAriaLabel.ShouldStartWith("Work Orders");
        workOrdersAriaLabel.ShouldBe("Work Orders (all)");
        component.Find(TestId(IndexPage.Elements.QuickLinkMyQueue)).GetAttribute("href")
            .ShouldBe(WorkOrderSearchUrlState.ForCard(SummaryCard.AssignedToMe).ToRelativeUri());
    }

    [Test]
    public async Task ShouldShowSignInPrompt_AndSendNoQuery_WhenAnonymous()
    {
        var bus = new StubBus();
        await using var ctx = CreateContext(bus, null, signedIn: false);

        var component = ctx.Render<IndexPage>();

        component.Find(TestId(IndexPage.Elements.SignInPrompt)).TextContent.ShouldBe("Sign in to see your work orders.");
        bus.SendCallCount.ShouldBe(0);
        component.FindComponents<KpiCard>().Count.ShouldBe(0);
        component.FindAll(TestId(IndexPage.Elements.QuickLinkWorkOrders)).Count.ShouldBe(0);
        component.FindAll(TestId(IndexPage.Elements.StatusDashboard)).Count.ShouldBe(0);
    }

    [Test]
    public async Task ShouldReload_OnWorkOrderChangedEvent()
    {
        var bus = new StubBus();
        await using var ctx = CreateContext(bus, User(true));
        var component = ctx.Render<IndexPage>();
        bus.SummaryRequestCount.ShouldBe(1);

        component.Instance.Handle(new WorkOrderChangedEvent(new StateCommandResult(new WorkOrder(), "Save", "saved")));

        await component.WaitForAssertionAsync(() => bus.SummaryRequestCount.ShouldBe(2));
    }
}
