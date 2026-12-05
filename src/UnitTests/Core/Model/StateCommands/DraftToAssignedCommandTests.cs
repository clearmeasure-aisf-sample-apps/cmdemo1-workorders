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
    public void ShouldThrow_When_ExecutedWithNoAssignee()
    {
        var creator = ObjectMother.Creator();
        var order = ObjectMother.DraftWorkOrder(creator);
        var command = new DraftToAssignedCommand(order, creator);
        Should.Throw<InvalidOperationException>(() => command.Execute(new StateCommandContext()))
            .Message.ShouldBe("A draft cannot be assigned without an assignee.");
    }

    [Test]
    public void TransitionVerbPastTenseShouldBeAssigned()
    {
        var employee = ObjectMother.Fulfiller();
        var order = WorkOrderBuilder.Create().WithStatus(WorkOrderStatus.Draft).CreatedBy(employee).Build();
        var command = new DraftToAssignedCommand(order, employee);

        command.TransitionVerbPastTense.ShouldBe("Assigned");
    }

    [Test]
    public void Execute_WhenAssigneeHasBotRole_ShouldRaiseWorkOrderAssignedToBotEvent()
    {
        var bot = ObjectMother.Bot();
        var command = BuildDraftToAssignedCommand(assignee: bot);

        command.Execute(new StateCommandContext());

        AssertBotEvent(command, bot);
    }

    [Test]
    public void Execute_WhenAssigneeHasBotPlusOtherRoles_ShouldRaiseWorkOrderAssignedToBotEvent()
    {
        var bot = EmployeeBuilder.Create("bot")
            .WithFirstName("Bot")
            .WithLastName("Bot")
            .WithEmail("b@x.com")
            .WithRole("Bot", canCreate: false, canFulfill: false)
            .WithRole("viewer", canCreate: false, canFulfill: false)
            .Build();
        var command = BuildDraftToAssignedCommand(assignee: bot);

        command.Execute(new StateCommandContext());

        AssertBotEvent(command, bot);
    }

    [Test]
    public void Execute_WhenAssigneeHasNoRoles_ShouldNotRaiseBotEvent()
    {
        var command = BuildDraftToAssignedCommand(
            assignee: ObjectMother.Employee("bot", "Bot", "Bot", "b@x.com"));

        command.Execute(new StateCommandContext());

        command.StateTransitionEvent.ShouldBe(null);
    }

    private static DraftToAssignedCommand BuildDraftToAssignedCommand(Employee? assignee)
    {
        var creator = ObjectMother.Creator();
        var order = WorkOrderBuilder.Create()
            .WithNumber("WO-42")
            .WithStatus(WorkOrderStatus.Draft)
            .CreatedBy(creator)
            .AssignedTo(assignee)
            .Build();
        return new DraftToAssignedCommand(order, creator);
    }

    private static void AssertBotEvent(DraftToAssignedCommand command, Employee bot)
    {
        var botEvent = command.StateTransitionEvent as WorkOrderAssignedToBotEvent;
        botEvent.ShouldNotBeNull();
        botEvent.WorkOrderNumber.ShouldBe("WO-42");
        botEvent.BotUserId.ShouldBe(bot.Id);
    }

    protected override StateCommandBase GetStateCommand(WorkOrder order, Employee employee)
    {
        return new DraftToAssignedCommand(order, employee);
    }
}
