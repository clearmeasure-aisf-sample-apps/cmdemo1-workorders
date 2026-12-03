using Bunit;
using ClearMeasure.Bootcamp.Core;
using ClearMeasure.Bootcamp.Core.Model;
using ClearMeasure.Bootcamp.Core.Model.StateCommands;
using ClearMeasure.Bootcamp.Core.Queries;
using ClearMeasure.Bootcamp.UI.Shared;
using ClearMeasure.Bootcamp.UI.Shared.Components;
using ClearMeasure.Bootcamp.UI.Shared.Pages;
using ClearMeasure.Bootcamp.UI.Shared.Services;
using ClearMeasure.Bootcamp.UnitTests.UI.Shared.Pages;
using MediatR;
using Microsoft.Extensions.DependencyInjection;
using Palermo.BlazorMvc;
using Shouldly;

namespace ClearMeasure.Bootcamp.UnitTests.UI.Shared.Components;

[TestFixture]
public class SlaHealthCardTests
{
    [Test]
    public void ShouldRenderLoadingState_WhenInitializing()
    {
        var gate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var ctx = CreateContext(pending: gate.Task);
        var component = ctx.Render<SlaHealthCard>();

        var loading = component.Find(".sla-health-loading");
        loading.TextContent.ShouldBe("Loading...");
        loading.GetAttribute("role").ShouldBe("status");
        component.Find($"[data-testid='{SlaHealthCard.Elements.SlaHealthCard}']").ShouldNotBeNull();

        gate.SetResult();
    }

    [Test]
    public async Task ShouldRenderNoData_When_NoQualifyingOrders()
    {
        var ctx = CreateContext(new SlaHealth { CurrentMonthPercentage = null });
        var component = ctx.Render<SlaHealthCard>();

        await WaitUntilLoadedAsync(component);

        var noDataElement = component.Find(".sla-health-no-data");
        noDataElement.ShouldNotBeNull();
        noDataElement.TextContent.ShouldBe("No data");
    }

    [Test]
    public async Task ShouldRenderPercentage_WhenDataAvailable()
    {
        var health = new SlaHealth
        {
            CurrentMonthPercentage = 85m,
            LastMonthPercentage = 75m,
            CurrentMonthOrderCount = 20,
            LastMonthOrderCount = 20
        };

        var ctx = CreateContext(health);
        var component = ctx.Render<SlaHealthCard>();

        await WaitUntilLoadedAsync(component);

        var valueElement = component.Find(".sla-health-value");
        valueElement.ShouldNotBeNull();
        valueElement.TextContent.ShouldContain("85%");
    }

    [Test]
    public async Task ShouldRenderTrendArrow_AndTextLabel()
    {
        var health = new SlaHealth
        {
            CurrentMonthPercentage = 90m,
            LastMonthPercentage = 75m,
            CurrentMonthOrderCount = 20,
            LastMonthOrderCount = 20
        };

        var ctx = CreateContext(health);
        var component = ctx.Render<SlaHealthCard>();

        await WaitUntilLoadedAsync(component);

        var trendElement = component.Find(".sla-health-trend");
        trendElement.ShouldNotBeNull();
        // Text label, not color only
        trendElement.TextContent.ShouldBe("↑ up from 75%");
    }

    [Test]
    public async Task ShouldRenderProgressBar_With_AriaValueNow()
    {
        var health = new SlaHealth
        {
            CurrentMonthPercentage = 75m,
            LastMonthPercentage = 75m,
            CurrentMonthOrderCount = 20,
            LastMonthOrderCount = 20
        };

        var ctx = CreateContext(health);
        var component = ctx.Render<SlaHealthCard>();

        await WaitUntilLoadedAsync(component);

        var progressBar = component.Find("[role='progressbar']");
        progressBar.ShouldNotBeNull();
        progressBar.GetAttribute("aria-label")!.ShouldBe("Work orders meeting SLA this month");
        progressBar.GetAttribute("aria-valuenow")!.ShouldBe("75");
        progressBar.GetAttribute("aria-valuemin")!.ShouldBe("0");
        progressBar.GetAttribute("aria-valuemax")!.ShouldBe("100");
        progressBar.GetAttribute("aria-valuetext")!.ShouldBe("75%");
    }

    [Test]
    public async Task ShouldRenderOrderCount()
    {
        var health = new SlaHealth
        {
            CurrentMonthPercentage = 80m,
            LastMonthPercentage = 80m,
            CurrentMonthOrderCount = 5,
            LastMonthOrderCount = 5
        };

        var ctx = CreateContext(health);
        var component = ctx.Render<SlaHealthCard>();

        await WaitUntilLoadedAsync(component);

        var subtitle = component.Find(".sla-health-subtitle");
        subtitle.ShouldNotBeNull();
        subtitle.TextContent.ShouldBe("5 work orders");
    }

    [Test]
    public async Task ShouldPluralizeWorkOrderCount()
    {
        var health = new SlaHealth
        {
            CurrentMonthPercentage = 80m,
            LastMonthPercentage = 80m,
            CurrentMonthOrderCount = 1,
            LastMonthOrderCount = 1
        };

        var ctx = CreateContext(health);
        var component = ctx.Render<SlaHealthCard>();

        await WaitUntilLoadedAsync(component);

        var subtitle = component.Find(".sla-health-subtitle");
        subtitle.TextContent.ShouldBe("1 work order");
    }

    [Test]
    public void ShouldHandleWorkOrderChangedEvent()
    {
        var health = new SlaHealth
        {
            CurrentMonthPercentage = 80m,
            LastMonthPercentage = 80m,
            CurrentMonthOrderCount = 10,
            LastMonthOrderCount = 10
        };

        var ctx = CreateContext(health);
        var component = ctx.Render<SlaHealthCard>();

        var cardInstance = component.Instance;

        var workOrder = new WorkOrder
        {
            Number = "WO-001",
            Title = "Test work order",
            Status = WorkOrderStatus.Complete
        };

        var @event = new WorkOrderChangedEvent(new StateCommandResult(workOrder));

        // Should not throw
        cardInstance.Handle(@event);
    }

    [Test]
    public async Task ShouldShowTrendDown()
    {
        var health = new SlaHealth
        {
            CurrentMonthPercentage = 60m,
            LastMonthPercentage = 80m,
            CurrentMonthOrderCount = 20,
            LastMonthOrderCount = 20
        };

        var ctx = CreateContext(health);
        var component = ctx.Render<SlaHealthCard>();

        await WaitUntilLoadedAsync(component);

        var trendElement = component.Find(".sla-health-trend");
        trendElement.TextContent.ShouldBe("↓ down from 80%");
    }

    [Test]
    public async Task ShouldShowTrendFlat()
    {
        var health = new SlaHealth
        {
            CurrentMonthPercentage = 75m,
            LastMonthPercentage = 75m,
            CurrentMonthOrderCount = 20,
            LastMonthOrderCount = 20
        };

        var ctx = CreateContext(health);
        var component = ctx.Render<SlaHealthCard>();

        await WaitUntilLoadedAsync(component);

        var trendElement = component.Find(".sla-health-trend");
        trendElement.TextContent.ShouldBe("— flat at 75%");
    }

    [Test]
    public async Task ShouldRenderLoadedState_WithPercentageTrendAndBar()
    {
        var health = new SlaHealth
        {
            CurrentMonthPercentage = 85m,
            LastMonthPercentage = 75m,
            CurrentMonthOrderCount = 20,
            LastMonthOrderCount = 20
        };

        var ctx = CreateContext(health);
        var component = ctx.Render<SlaHealthCard>();

        await WaitUntilLoadedAsync(component);

        var root = component.Find($"[data-testid='{SlaHealthCard.Elements.SlaHealthCard}']");
        var className = root.GetAttribute("class");
        className.ShouldNotBeNull();
        className.ShouldContain("sla-health-card--loaded");
        className.ShouldNotContain("sla-health-card--empty");
        component.Find(".sla-health-value").TextContent.ShouldBe("85%");
        var trend = component.Find(".sla-health-trend");
        trend.TextContent.ShouldBe("↑ up from 75%");
        trend.GetAttribute("title").ShouldBe("↑ up from 75%");
        var bar = component.Find(".sla-health-bar");
        bar.GetAttribute("role").ShouldBe("progressbar");
        bar.GetAttribute("style").ShouldNotBeNull().ShouldContain("width: 85%");
    }

    [Test]
    public async Task ShouldRenderEmptyStateClass_WhenCurrentMonthPercentageIsNull()
    {
        var ctx = CreateContext(new SlaHealth { CurrentMonthPercentage = null });
        var component = ctx.Render<SlaHealthCard>();

        await WaitUntilLoadedAsync(component);

        var root = component.Find($"[data-testid='{SlaHealthCard.Elements.SlaHealthCard}']");
        var className = root.GetAttribute("class");
        className.ShouldNotBeNull();
        className.ShouldContain("sla-health-card--empty");
        className.ShouldNotContain("sla-health-card--loaded");
        component.Find(".sla-health-no-data").TextContent.ShouldBe("No data");
        component.FindAll(".sla-health-value").Count.ShouldBe(0);
    }

    [Test]
    public async Task ShouldRenderEmptyState_When_SlaHealthQueryThrows()
    {
        var ctx = CreateContext(throwOnSend: true);
        var component = ctx.Render<SlaHealthCard>();

        await WaitUntilLoadedAsync(component);

        var root = component.Find($"[data-testid='{SlaHealthCard.Elements.SlaHealthCard}']");
        root.GetAttribute("class").ShouldNotBeNull().ShouldContain("sla-health-card--empty");
        component.Find($"[data-testid='{SlaHealthCard.Elements.SlaHealthNoData}']").TextContent.ShouldBe("No data");
        component.FindAll(".sla-health-value").Count.ShouldBe(0);
    }

    [Test]
    public void ShouldStyleCardWithSidebarTokens_InsteadOfSuccessFill()
    {
        var path = Path.GetFullPath(Path.Combine(
            NUnit.Framework.TestContext.CurrentContext.TestDirectory,
            "..", "..", "..", "..", "UI.Shared", "Components", "SlaHealthCard.razor.css"));
        File.Exists(path).ShouldBeTrue($"Expected scoped stylesheet at {path}");
        var css = File.ReadAllText(path);

        css.ShouldContain(".sla-health-card--empty");
        css.ShouldContain("color: var(--sidebar-muted)");
        css.ShouldContain("border: 1px solid var(--sidebar-border)");
        css.ShouldContain("background: var(--sidebar-badge-bg)");
        css.ShouldContain("background: var(--sidebar-accent)");
        css.ShouldNotContain("var(--status-complete-bg)");
        css.ShouldNotContain("rgba(4, 120, 87, 0.2)");
        css.ShouldNotContain("var(--font-size-small)");
    }

    private static Task WaitUntilLoadedAsync(IRenderedComponent<SlaHealthCard> component) =>
        component.WaitForStateAsync(() => component.FindAll(".sla-health-loading").Count == 0);

    private static BunitContext CreateContext(SlaHealth? health = null, Task? pending = null, bool throwOnSend = false)
    {
        var ctx = new BunitContext();
        ctx.Services.AddLogging();
        ctx.Services.AddSingleton<IBus>(new StubSlaHealthBus(health, pending, throwOnSend));
        ctx.Services.AddSingleton<IUiBus>(new StubUiBus());
        ctx.Services.AddSingleton<IFeatureFlags>(new StubFeatureFlags());
        return ctx;
    }

    private class StubSlaHealthBus(SlaHealth? health = null, Task? pending = null, bool throwOnSend = false) : Bus(null!)
    {
        private readonly SlaHealth _health = health ?? new SlaHealth
        {
            CurrentMonthPercentage = null,
            LastMonthPercentage = null,
            CurrentMonthOrderCount = 0,
            LastMonthOrderCount = 0
        };

        public override async Task<TResponse> Send<TResponse>(IRequest<TResponse> request)
        {
            if (pending is not null)
            {
                await pending;
            }

            if (request is SlaHealthQuery)
            {
                if (throwOnSend)
                {
                    throw new InvalidOperationException("SLA health query failed.");
                }

                return (TResponse)(object)_health;
            }

            throw new NotImplementedException();
        }
    }
}
