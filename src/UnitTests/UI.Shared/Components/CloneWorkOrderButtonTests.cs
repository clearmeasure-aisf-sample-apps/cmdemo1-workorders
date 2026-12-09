using Bunit;
using Bunit.TestDoubles;
using ClearMeasure.Bootcamp.Core;
using ClearMeasure.Bootcamp.Core.Model;
using ClearMeasure.Bootcamp.Core.Model.StateCommands;
using ClearMeasure.Bootcamp.UI.Shared.Components;
using ClearMeasure.Bootcamp.UI.Shared.Pages;
using MediatR;
using Microsoft.Extensions.DependencyInjection;
using ClearMeasure.Bootcamp.UI.Shared;
using ClearMeasure.Bootcamp.UnitTests.TestSupport;
using Shouldly;

namespace ClearMeasure.Bootcamp.UnitTests.UI.Shared.Components;

[TestFixture]
public class CloneWorkOrderButtonTests
{
    [Test]
    public async Task ShouldSendCloneCommandAndOpenTheNewDraft_WhenClicked()
    {
        var sourceId = Guid.NewGuid();
        var creatorId = Guid.NewGuid();
        var bus = new StubCloneBus(CloneWorkOrderResult.Created(WorkOrderBuilder.Create().WithNumber("WO-CLONE").Build()));
        await using var ctx = ComponentContextBuilder.WithStubBuses(bus);
        var cut = Render(ctx, sourceId, creatorId);

        await cut.Find(ButtonSelector).ClickAsync(new());

        bus.LastCommand.ShouldBe(new CloneWorkOrderCommand(sourceId, creatorId));
        ctx.Services.GetRequiredService<BunitNavigationManager>().Uri
            .ShouldEndWith("/workorder/manage/WO-CLONE?mode=Edit");
    }

    [Test]
    public async Task ShouldShowTheFailure_WhenCloneFails()
    {
        var bus = new StubCloneBus(CloneWorkOrderResult.Failed("Work order not found."));
        await using var ctx = ComponentContextBuilder.WithStubBuses(bus);
        var cut = Render(ctx, Guid.NewGuid(), Guid.NewGuid());

        await cut.Find(ButtonSelector).ClickAsync(new());

        cut.Find($"[data-testid='{nameof(WorkOrderManage.Elements.CloneWorkOrderError)}']")
            .TextContent.ShouldBe("Work order not found.");
    }

    private static string ButtonSelector => $"[data-testid='{nameof(WorkOrderManage.Elements.CloneWorkOrder)}']";

    private static IRenderedComponent<CloneWorkOrderButton> Render(BunitContext ctx, Guid sourceId, Guid creatorId) =>
        ctx.Render<CloneWorkOrderButton>(parameters => parameters
            .Add(p => p.SourceWorkOrderId, sourceId)
            .Add(p => p.CreatorId, creatorId));

    private sealed class StubCloneBus(CloneWorkOrderResult result) : Bus(null!)
    {
        public CloneWorkOrderCommand? LastCommand { get; private set; }

        public override Task<TResponse> Send<TResponse>(IRequest<TResponse> request)
        {
            LastCommand = request as CloneWorkOrderCommand;
            return Task.FromResult((TResponse)(object)result);
        }
    }
}
