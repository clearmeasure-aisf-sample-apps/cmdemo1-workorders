using ClearMeasure.Bootcamp.Core;
using ClearMeasure.Bootcamp.Core.Model;
using ClearMeasure.Bootcamp.Core.Model.StateCommands;
using ClearMeasure.Bootcamp.Core.Queries;
using ClearMeasure.Bootcamp.Core.Services;
using ClearMeasure.Bootcamp.UnitTests.UI.Client.Authentication;
using ClearMeasure.Bootcamp.UI.Shared;
using ClearMeasure.Bootcamp.UI.Shared.Components;
using ClearMeasure.Bootcamp.UI.Shared.Pages;
using ClearMeasure.Bootcamp.UnitTests.UI.Shared.Pages;
using MediatR;
using Microsoft.Extensions.DependencyInjection;
using Palermo.BlazorMvc;
using Shouldly;
using Bunit;

namespace ClearMeasure.Bootcamp.UnitTests.UI.Shared.Components;

[TestFixture]
public class MyWorkOrdersTests
{
    [Test]
    public async Task ShouldInitializeWithZeroCount()
    {
        await using var ctx = new BunitContext();

        // Arrange
        AddWorkOrderServices(ctx, new StubBusWithNoWorkOrders());

        // Act
        var component = ctx.Render<MyWorkOrders>();

        // Assert
        component.Instance.Count.ShouldBe(0);
    }

    [Test]
    public async Task ShouldRenderTooltipWithExactTitle()
    {
        await using var ctx = new BunitContext();

        AddWorkOrderServices(ctx, new StubBusWithNoWorkOrders());

        var component = ctx.Render<MyWorkOrders>();

        var tooltip = component.Find($"[data-testid='{nameof(MyWorkOrders.Elements.MyWorkOrdersTooltip)}']");
        tooltip.GetAttribute("title")!.ShouldBe("Work orders you created");
    }

    [Test]
    public async Task ShouldLoadWorkOrdersForCurrentUserOnInitialization()
    {
        await using var ctx = new BunitContext();

        // Arrange
        var currentUser = new Employee("jpalermo", "Jeffrey", "Palermo", "jeffrey@example.com");
        AddWorkOrderServices(ctx, new StubBusWithWorkOrders(currentUser));

        // Act
        var component = ctx.Render<MyWorkOrders>();

        // Assert
        component.Instance.Count.ShouldBe(2);
    }

    [Test]
    public async Task ShouldHandleWorkOrderChangedEventAndIncrementCount()
    {
        await using var ctx = new BunitContext();

        // Arrange
        var currentUser = new Employee("jpalermo", "Jeffrey", "Palermo", "jeffrey@example.com");
        AddWorkOrderServices(ctx, new StubBusWithWorkOrders(currentUser));

        var component = ctx.Render<MyWorkOrders>();
        component.Instance.Count.ShouldBe(2);

        var newWorkOrder = new WorkOrder
        {
            Number = "WO-003",
            Title = "New work order",
            Status = WorkOrderStatus.Draft,
            Creator = currentUser
        };

        component.Instance.Handle(ChangedEventFor(newWorkOrder));

        component.Instance.Count.ShouldBe(3);
    }

    [Test]
    public async Task ShouldNotDuplicateWorkOrdersWhenHandlingSameEvent()
    {
        await using var ctx = new BunitContext();

        // Arrange
        var currentUser = new Employee("jpalermo", "Jeffrey", "Palermo", "jeffrey@example.com");
        AddWorkOrderServices(ctx, new StubBusWithWorkOrders(currentUser));

        var component = ctx.Render<MyWorkOrders>();
        var initialCount = component.Instance.Count;

        // Act - Handle the same work order event twice
        var workOrder = new WorkOrder
        {
            Id = Guid.NewGuid(),
            Number = "WO-003",
            Title = "New work order",
            Status = WorkOrderStatus.Draft,
            Creator = currentUser
        };

        var workOrderChangedEvent = ChangedEventFor(workOrder);
        component.Instance.Handle(workOrderChangedEvent);
        component.Instance.Handle(workOrderChangedEvent);

        component.Instance.Count.ShouldBe(initialCount + 1);
    }

    [Test]
    public async Task ShouldHandleNullCurrentUser()
    {
        await using var ctx = new BunitContext();

        AddWorkOrderServices(ctx, new StubBusWithNoWorkOrders());

        // Act
        var component = ctx.Render<MyWorkOrders>();

        // Assert
        component.Instance.Count.ShouldBe(0);
    }

    private static WorkOrderChangedEvent ChangedEventFor(WorkOrder workOrder) =>
        new(new StateCommandResult(workOrder));

    private static void AddWorkOrderServices(BunitContext ctx, IBus bus, IUserSession? userSession = null)
    {
        ctx.Services.AddSingleton(bus);
        ctx.Services.AddSingleton(userSession ?? new StubUserSession());
        ctx.Services.AddSingleton<IUiBus>(new StubUiBus());
    }

    private class StubBusWithWorkOrders(Employee creator) : Bus(null!)
    {
        public override Task<TResponse> Send<TResponse>(IRequest<TResponse> request)
        {
            if (request is WorkOrderSpecificationQuery)
            {
                var workOrders = new[]
                {
                    new WorkOrder
                    {
                        Number = "WO-001",
                        Title = "Fix broken door",
                        Status = WorkOrderStatus.Draft,
                        Creator = creator
                    },
                    new WorkOrder
                    {
                        Number = "WO-002",
                        Title = "Replace light bulb",
                        Status = WorkOrderStatus.Assigned,
                        Creator = creator
                    }
                };
                return Task.FromResult<TResponse>((TResponse)(object)workOrders);
            }

            throw new NotImplementedException();
        }
    }

    private class StubBusWithNoWorkOrders() : Bus(null!)
    {
        public override Task<TResponse> Send<TResponse>(IRequest<TResponse> request)
        {
            if (request is WorkOrderSpecificationQuery)
            {
                var emptyWorkOrders = Array.Empty<WorkOrder>();
                return Task.FromResult((TResponse)(object)emptyWorkOrders);
            }

            throw new NotImplementedException();
        }
    }
}
