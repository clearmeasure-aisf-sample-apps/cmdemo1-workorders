using ClearMeasure.Bootcamp.Core.Model;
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
        var employee = new Employee();
        var order = new WorkOrder()
        {
            Status = WorkOrderStatus.Complete,
            Creator = employee
        };

        var command = new DraftToAssignedCommand(order, employee);
        Assert.That(command.IsValid(), Is.False);
    }

    [Test]
    public void ShouldNotBeValidWithWrongEmployee()
    {
        var employee = new Employee();
        var differentEmployee = new Employee();
        var order = new WorkOrder()
        {
            Status = WorkOrderStatus.Draft,
            Assignee = employee
        };

        var command = new DraftToAssignedCommand(order, differentEmployee);
        Assert.That(command.IsValid(), Is.False);
    }

    [Test]
    public void ShouldBeValid()
    {
        var employee = new Employee();
        var order = new WorkOrder()
        {
            Status = WorkOrderStatus.Draft,
            Creator = employee
        };

        var command = new DraftToAssignedCommand(order, employee);
        Assert.That(command.IsValid(), Is.True);
    }

    [Test]
    public void ShouldTransitionStateProperly()
    {
        var employee = new Employee();
        var order = new WorkOrder()
        {
            Number = "123",
            Status = WorkOrderStatus.Draft,
            Creator = employee
        };

        var command = new DraftToAssignedCommand(order, employee);
        command.Execute(new StateCommandContext());

        Assert.That(order.Status, Is.EqualTo(WorkOrderStatus.Assigned));
        Assert.That(order.AssignedDate, Is.Not.Null);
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

    [Test]
    public void Execute_WhenAssigneeIsNull_ShouldNotRaiseBotEvent()
    {
        var command = BuildDraftToAssignedCommand(assignee: null);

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
        botEvent!.WorkOrderNumber.ShouldBe("WO-42");
        botEvent.BotUserId.ShouldBe(bot.Id);
    }

    protected override StateCommandBase GetStateCommand(WorkOrder order, Employee employee)
    {
        return new DraftToAssignedCommand(order, employee);
    }
}
