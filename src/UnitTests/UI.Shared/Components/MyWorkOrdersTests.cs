using ClearMeasure.Bootcamp.Core;
using ClearMeasure.Bootcamp.Core.Model;
using ClearMeasure.Bootcamp.Core.Model.StateCommands;
using ClearMeasure.Bootcamp.Core.Queries;
using ClearMeasure.Bootcamp.Core.Services;
using ClearMeasure.Bootcamp.UnitTests.TestSupport;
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
        var initialCount = component.Instance.Count;

        // Act
        var newWorkOrder = new WorkOrder
        {
            Number = "WO-003",
            Title = "New work order",
            Status = WorkOrderStatus.Draft,
            Creator = currentUser
        };

        var workOrderChangedEvent = new WorkOrderChangedEvent(
            new StateCommandResult(newWorkOrder)
        );

        initialCount.ShouldBe(2);
        component.Instance.Handle(workOrderChangedEvent);

        // Assert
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

        var workOrderChangedEvent = new WorkOrderChangedEvent(
            new StateCommandResult(workOrder)
        );

        component.Instance.Handle(workOrderChangedEvent);
        component.Instance.Handle(workOrderChangedEvent);

        // Assert - Count should only increment by 1 due to HashSet behavior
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


    [Test]
    public async Task ShouldRenderRowPerWorkOrderWithNumberTitleStatusAndDaysOpen()
    {
        // Arrange: clock frozen at 2026-01-15T12:00Z.
        var currentUser = EmployeeBuilder.Create("jpalermo")
            .WithFirstName("Jeffrey").WithLastName("Palermo").WithEmail("jeffrey@example.com").Build();
        var now = new DateTimeOffset(2026, 1, 15, 12, 0, 0, TimeSpan.Zero);
        await using var ctx = await CreateDatedWorkOrdersContextAsync(currentUser, now,
            WorkOrderBuilder.Create().WithNumber("WO-010").WithTitle("Repair organ bellows")
                .WithStatus(WorkOrderStatus.InProgress).CreatedBy(currentUser)
                .CreatedAt(now.AddDays(-3).UtcDateTime).Build(),
            WorkOrderBuilder.Create().WithNumber("WO-011").WithTitle("Tune the piano")
                .WithStatus(WorkOrderStatus.Draft).CreatedBy(currentUser)
                .CreatedAt(now.AddDays(-1).UtcDateTime).Build());
        var component = ctx.Render<MyWorkOrders>();

        // Assert
        var row = component.Find("[data-testid='MyWorkOrderRow-WO-010']");
        row.GetAttribute("href").ShouldBe("/workorder/manage/WO-010?mode=Edit");
        row.TextContent.ShouldContain("WO-010");
        row.TextContent.ShouldContain("Repair organ bellows");
        row.TextContent.ShouldContain("In Progress");
        row.TextContent.ShouldContain("3 days open");

        var draftRow = component.Find("[data-testid='MyWorkOrderRow-WO-011']");
        draftRow.GetAttribute("href").ShouldBe("/workorder/manage/WO-011?mode=Edit");
        draftRow.TextContent.ShouldContain("Draft");
        draftRow.TextContent.ShouldContain("1 day open");
    }

    [Test]
    public async Task ShouldFlagOnlyAssignedOrInProgressOrdersOlderThanThreshold()
    {
        // Arrange
        var currentUser = EmployeeBuilder.Create("jpalermo")
            .WithFirstName("Jeffrey").WithLastName("Palermo").WithEmail("jeffrey@example.com").Build();
        var now = new DateTimeOffset(2026, 1, 15, 12, 0, 0, TimeSpan.Zero);
        var eightDaysAgo = now.AddDays(-8).UtcDateTime;
        await using var ctx = await CreateDatedWorkOrdersContextAsync(currentUser, now,
            DatedOrder("WO-020", WorkOrderStatus.Assigned, currentUser, eightDaysAgo),
            DatedOrder("WO-021", WorkOrderStatus.InProgress, currentUser, eightDaysAgo),
            DatedOrder("WO-022", WorkOrderStatus.Assigned, currentUser, now.AddDays(-7).UtcDateTime),
            DatedOrder("WO-023", WorkOrderStatus.Draft, currentUser, now.AddDays(-30).UtcDateTime));
        var component = ctx.Render<MyWorkOrders>();

        // Assert
        AssertRowOverdueFlag(component, "WO-020", true);
        AssertRowOverdueFlag(component, "WO-021", true);
        AssertRowOverdueFlag(component, "WO-022", false);
        AssertRowOverdueFlag(component, "WO-023", false);
    }

    private static void AddWorkOrderServices(BunitContext ctx, IBus bus, IUserSession? userSession = null)
    {
        ctx.Services.AddSingleton(bus);
        ctx.Services.AddSingleton<IUserSession>(userSession ?? new StubUserSession());
        ctx.Services.AddSingleton<IUiBus>(new StubUiBus());
        ctx.Services.AddSingleton<TimeProvider>(ChurchClock.AtUtc(new DateTimeOffset(2026, 1, 15, 12, 0, 0, TimeSpan.Zero)));
    }

    internal static WorkOrder DatedOrder(string number, WorkOrderStatus status, Employee creator, DateTime since) =>
        WorkOrderBuilder.Create()
            .WithNumber(number)
            .WithStatus(status)
            .CreatedBy(creator)
            .CreatedAt(since)
            .AssignedAt(since)
            .Build();

    private static async Task<BunitContext> CreateDatedWorkOrdersContextAsync(Employee currentUser, DateTimeOffset now, params WorkOrder[] orders)
    {
        var ctx = new BunitContext();
        ctx.Services.AddSingleton<IBus>(new StubBusWithDatedWorkOrders(orders));
        ctx.Services.AddSingleton<IUserSession>(new StubUserSession(currentUser));
        ctx.Services.AddSingleton<IUiBus>(new StubUiBus());
        ctx.Services.AddSingleton<TimeProvider>(ChurchClock.AtUtc(now));
        return ctx;
    }

    private static void AssertRowOverdueFlag(IRenderedComponent<MyWorkOrders> component, string number, bool overdue)
    {
        var row = component.Find($"[data-testid='MyWorkOrderRow-{number}']");
        if (overdue)
        {
            row.ClassList.ShouldContain("my-work-order-row--overdue");
            return;
        }

        row.ClassList.ShouldNotContain("my-work-order-row--overdue");
    }

    private class StubBusWithDatedWorkOrders(params WorkOrder[] orders) : Bus(null!)
    {
        public override Task<TResponse> Send<TResponse>(IRequest<TResponse> request)
        {
            if (request is WorkOrderSpecificationQuery)
            {
                return Task.FromResult((TResponse)(object)orders);
            }

            throw new NotImplementedException();
        }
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
