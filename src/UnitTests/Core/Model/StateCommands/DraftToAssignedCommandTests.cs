using ClearMeasure.Bootcamp.Core.Model;
using ClearMeasure.Bootcamp.Core.Model.Constants;
using ClearMeasure.Bootcamp.Core.Model.Events;
using ClearMeasure.Bootcamp.Core.Model.StateCommands;
using ClearMeasure.Bootcamp.Core.Services;
using ClearMeasure.Bootcamp.UnitTests.TestSupport;
using Shouldly;

namespace ClearMeasure.Bootcamp.UnitTests.Core.Model.StateCommands;

[TestFixture]
public class DraftToAssignedCommandTests : StateCommandBaseTests
{
    [Test]
    public void ShouldNotBeValidInWrongStatus()
    {
        var creator = EmployeeBuilder.Create("creator").WithRole("Creator", canCreate: true, canFulfill: false).Build();
        var order = WorkOrderBuilder.For(creator, WorkOrderStatus.Complete).Build();

        var command = new DraftToAssignedCommand(order, creator);

        command.IsValid().ShouldBeFalse();
    }

    [Test]
    public void ShouldNotBeValidWithWrongEmployee()
    {
        var creator = EmployeeBuilder.Create("creator").WithRole("Creator", canCreate: true, canFulfill: false).Build();
        var other = EmployeeBuilder.Create("other").Build();
        var assignee = EmployeeBuilder.Create("assignee").Build();
        var order = WorkOrderBuilder.For(creator, WorkOrderStatus.Draft).AssignedTo(assignee).Build();

        var command = new DraftToAssignedCommand(order, other);

        command.IsValid().ShouldBeFalse();
    }

    [Test]
    public void ShouldBeValid()
    {
        var creator = EmployeeBuilder.Create("creator").WithRole("Creator", canCreate: true, canFulfill: false).Build();
        var order = WorkOrderBuilder.For(creator, WorkOrderStatus.Draft).Build();

        var command = new DraftToAssignedCommand(order, creator);

        command.IsValid().ShouldBeTrue();
    }

    [Test]
    public void ShouldTransitionStateProperly()
    {
        var creator = EmployeeBuilder.Create("creator").WithRole("Creator", canCreate: true, canFulfill: false).Build();
        var assignee = EmployeeBuilder.Create("assignee").Build();
        var order = WorkOrderBuilder.For(creator, WorkOrderStatus.Draft).AssignedTo(assignee).Build();

        var command = new DraftToAssignedCommand(order, creator);
        command.Execute(new StateCommandContext());

        order.Status.ShouldBe(WorkOrderStatus.Assigned);
        order.AssignedDate.ShouldNotBeNull();
    }

    [Test]
    public void WhenAssigneeHasBotRole_ThenBotEventCarriesNumberAndBotId()
    {
        var creator = EmployeeBuilder.Create("creator").WithRole("Creator", canCreate: true, canFulfill: false).Build();
        var bot = EmployeeBuilder.Create("bot").WithRole(Roles.Bot, canCreate: false, canFulfill: false).Build();
        var order = WorkOrderBuilder.For(creator, WorkOrderStatus.Draft).AssignedTo(bot).Build();

        var command = new DraftToAssignedCommand(order, creator);
        command.Execute(new StateCommandContext());

        var botEvent = command.StateTransitionEvent.ShouldBeOfType<WorkOrderAssignedToBotEvent>();
        botEvent.WorkOrderNumber.ShouldBe(order.Number);
        botEvent.BotUserId.ShouldBe(bot.Id);
    }

    [Test]
    public void WhenBotAssignedAndNumberIsNull_ThenBotEventHasEmptyNumber()
    {
        var creator = EmployeeBuilder.Create("creator").WithRole("Creator", canCreate: true, canFulfill: false).Build();
        var bot = EmployeeBuilder.Create("bot").WithRole(Roles.Bot, canCreate: false, canFulfill: false).Build();
        var order = WorkOrderBuilder.For(creator, WorkOrderStatus.Draft).AssignedTo(bot).Build();
        order.Number = null;

        var command = new DraftToAssignedCommand(order, creator);
        command.Execute(new StateCommandContext());

        var botEvent = command.StateTransitionEvent.ShouldBeOfType<WorkOrderAssignedToBotEvent>();
        botEvent.WorkOrderNumber.ShouldBe(string.Empty);
    }

    [Test]
    public void WhenAssigneeLacksBotRole_ThenEventIsNotBotEvent()
    {
        var creator = EmployeeBuilder.Create("creator").WithRole("Creator", canCreate: true, canFulfill: false).Build();
        var assignee = EmployeeBuilder.Create("assignee").WithRole("Fulfiller", canCreate: false, canFulfill: true).Build();
        var order = WorkOrderBuilder.For(creator, WorkOrderStatus.Draft).AssignedTo(assignee).Build();

        var command = new DraftToAssignedCommand(order, creator);
        command.Execute(new StateCommandContext());

        command.StateTransitionEvent.ShouldBeNull();
    }

    [Test]
    public void WhenAssigneeIsNull_ThenNoBotEventAndAssignedDateSet()
    {
        var creator = EmployeeBuilder.Create("creator").WithRole("Creator", canCreate: true, canFulfill: false).Build();
        var order = WorkOrderBuilder.For(creator, WorkOrderStatus.Draft).AssignedTo(null).Build();

        var command = new DraftToAssignedCommand(order, creator);
        command.Execute(new StateCommandContext());

        command.StateTransitionEvent.ShouldBeNull();
        order.AssignedDate.ShouldNotBeNull();
    }

    protected override StateCommandBase GetStateCommand(WorkOrder order, Employee employee)
    {
        return new DraftToAssignedCommand(order, employee);
    }
}
