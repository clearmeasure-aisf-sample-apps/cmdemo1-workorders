using ClearMeasure.Bootcamp.Core;
using ClearMeasure.Bootcamp.Core.Model;
using ClearMeasure.Bootcamp.Core.Model.StateCommands;
using ClearMeasure.Bootcamp.Core.Queries;
using ClearMeasure.Bootcamp.UI.Shared.Components;
using ClearMeasure.Bootcamp.UI.Shared.Pages;
using ClearMeasure.Bootcamp.UnitTests.TestSupport;
using MediatR;
using Shouldly;
using Bunit;

namespace ClearMeasure.Bootcamp.UnitTests.UI.Shared.Components;

[TestFixture]
public class UnassignedBadgeTests
{
    [Test]
    public async Task ShouldRenderCount_WhenUnassignedWorkOrdersExist()
    {
        var bus = new StubBus();
        bus.Count = 3;
        await using var ctx = ComponentContextBuilder.WithStubBuses(bus);

        var component = RenderBadge(ctx);
        await component.WaitForStateAsync(() => component.Instance.Count == 3);

        var link = component.Find($"[data-testid='{nameof(UnassignedBadge.Elements.UnassignedBadge)}']");
        link.QuerySelector("span.nav-badge")!.TextContent.ShouldStartWith("3");
        link.GetAttribute("href").ShouldBe("workorder/search?Status=Draft");
        link.GetAttribute("title").ShouldBe("Unassigned work orders (3)");
    }

    [Test]
    public async Task ShouldStayHidden_WhenCountIsZero()
    {
        var bus = new StubBus();
        await using var ctx = ComponentContextBuilder.WithStubBuses(bus);

        var component = RenderBadge(ctx);

        component.FindAll("a").ShouldBeEmpty();
        component.Instance.Count.ShouldBe(0);
    }

    [Test]
    public async Task ShouldRefreshCount_WhenWorkOrderChangedEventArrives()
    {
        var bus = new StubBus();
        await using var ctx = ComponentContextBuilder.WithStubBuses(bus);

        var component = RenderBadge(ctx);
        component.Instance.Count.ShouldBe(0);

        bus.Count = 2;
        var order = WorkOrderBuilder.Create().WithNumber("UAC-EV").Build();
        component.Instance.Handle(new WorkOrderChangedEvent(new StateCommandResult(order)));

        await component.WaitForStateAsync(() => component.Instance.Count == 2);
    }

    [Test]
    public async Task ShouldKeepLastCount_WhenQueryFails()
    {
        var bus = new StubBus();
        bus.Count = 4;
        await using var ctx = ComponentContextBuilder.WithStubBuses(bus);

        var component = RenderBadge(ctx);
        await component.WaitForStateAsync(() => component.Instance.Count == 4);

        bus.Throw = true;
        component.Instance.Handle(new WorkOrderChangedEvent(new StateCommandResult(
            WorkOrderBuilder.Create().WithNumber("UAC-ERR").Build())));
        await Task.Delay(50);

        component.Instance.Count.ShouldBe(4);
    }

    private static IRenderedComponent<UnassignedBadge> RenderBadge(BunitContext ctx) =>
        ctx.Render<UnassignedBadge>(parameters => parameters.Add(p => p.RefreshInterval, TimeSpan.FromHours(1)));

    private sealed class StubBus : IBus
    {
        public int Count { get; set; }

        public bool Throw { get; set; }

        public List<object> Requests { get; } = [];

        public Task<TResponse> Send<TResponse>(IRequest<TResponse> request)
        {
            Requests.Add(request);
            if (request is UnassignedCountQuery)
            {
                if (Throw)
                {
                    throw new InvalidOperationException("bus down");
                }

                return Task.FromResult((TResponse)(object)new UnassignedCountResponse(Count));
            }

            throw new NotImplementedException();
        }

        public Task<object?> Send(object request) => throw new NotImplementedException();

        public Task Publish(INotification notification) => Task.CompletedTask;
    }
}