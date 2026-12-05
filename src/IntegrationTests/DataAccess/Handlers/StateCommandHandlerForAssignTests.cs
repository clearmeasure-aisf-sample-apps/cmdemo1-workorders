using ClearMeasure.Bootcamp.Core.Model;
using ClearMeasure.Bootcamp.Core.Model.StateCommands;
using ClearMeasure.Bootcamp.DataAccess.Handlers;
using ClearMeasure.Bootcamp.UnitTests.Core.Queries;
using ClearMeasure.Bootcamp.UnitTests.TestSupport;
using Microsoft.EntityFrameworkCore;
using Shouldly;

namespace ClearMeasure.Bootcamp.IntegrationTests.DataAccess.Handlers;

public class StateCommandHandlerForAssignTests : IntegratedTestBase
{
    [Test]
    public async Task ShouldSaveWorkOrderWithAssigneeAndCreator()
    {
        var currentUser = EmployeeBuilder.Create(TestData.UserName("assign_cu")).Build();
        var assignee = EmployeeBuilder.Create(TestData.UserName("assign_as")).Build();
        var order = WorkOrderBuilder.Create().WithId(Guid.Empty)
            .CreatedBy(currentUser).AssignedTo(assignee).Build();
        await StateCommandHandlerSteps.PersistAsync(currentUser, assignee);

        var result = await StateCommandHandlerSteps.HandleRemotedAsync(
            new DraftToAssignedCommand(order, currentUser));

        ThenAssignedWithParties(result.WorkOrder.Id, currentUser, assignee);
    }

    [Test]
    public async Task ShouldSaveWorkOrderWithOnlyCreatorRemotingCommand()
    {
        var o = Faker<WorkOrder>();
        o.Id = Guid.Empty;
        o.Status = WorkOrderStatus.Draft;
        var currentUser = Faker<Employee>();
        var assignee = Faker<Employee>();
        o.Creator = currentUser;
        o.Assignee = assignee;
        await using (var context = TestHost.GetRequiredService<DbContext>())
        {
            context.Add(currentUser);
            context.Add(assignee);
            context.Add(o);
            await context.SaveChangesAsync();
        }

        var command = new DraftToAssignedCommand(o, currentUser);
        var remotedCommand = RemotableRequestTests.SimulateRemoteObject(command);

        var handler = TestHost.GetRequiredService<StateCommandHandler>();
        var result = await handler.Handle(remotedCommand);

        var context3 = TestHost.GetRequiredService<DbContext>();
        var order = context3.Find<WorkOrder>(result.WorkOrder.Id) ?? throw new InvalidOperationException();
        order.Title.ShouldBe(order.Title);
        order.Description.ShouldBe(order.Description);
        order.Creator.ShouldBe(currentUser);
    }

    [Test]
    public async Task ShouldSaveWorkOrderWithOnlyCreatorRemotingWorkOrder()
    {
        var o = Faker<WorkOrder>();
        o.Id = Guid.Empty;
        o.Status = WorkOrderStatus.Draft;
        var currentUser = Faker<Employee>();
        var assignee = Faker<Employee>();
        o.Creator = currentUser;
        o.Assignee = assignee;
        await using (var context = TestHost.GetRequiredService<DbContext>())
        {
            context.Add(currentUser);
            context.Add(assignee);
            context.Add(o);
            await context.SaveChangesAsync();
        }

        var remotedOrder = RemotableRequestTests.SimulateRemoteObject(o);
        var command = new DraftToAssignedCommand(remotedOrder, currentUser);

        var handler = TestHost.GetRequiredService<StateCommandHandler>();
        var result = await handler.Handle(command);

        var context3 = TestHost.GetRequiredService<DbContext>();
        var order = context3.Find<WorkOrder>(result.WorkOrder.Id) ?? throw new InvalidOperationException();
        order.Title.ShouldBe(order.Title);
        order.Description.ShouldBe(order.Description);
        order.Creator.ShouldBe(currentUser);
    }

    [Test]
    public async Task ShouldRejectAssign_When_DraftHasNoAssignee()
    {
        var o = Faker<WorkOrder>();
        o.Id = Guid.Empty;
        o.Status = WorkOrderStatus.Draft;
        var currentUser = Faker<Employee>();
        o.Creator = currentUser;
        o.Assignee = null;
        await using (var context = TestHost.GetRequiredService<DbContext>())
        {
            context.Add(currentUser);
            context.Add(o);
            await context.SaveChangesAsync();
        }

        var handler = TestHost.GetRequiredService<StateCommandHandler>();
        var thrown = await Should.ThrowAsync<InvalidOperationException>(
            () => handler.Handle(new DraftToAssignedCommand(o, currentUser)));
        thrown.Message.ShouldBe("A draft cannot be assigned without an assignee.");

        var reloaded = await TestHost.GetRequiredService<DbContext>()
            .Set<WorkOrder>().AsNoTracking().Include(x => x.Assignee).SingleAsync(x => x.Id == o.Id);
        reloaded.Status.ShouldBe(WorkOrderStatus.Draft);
        reloaded.Assignee.ShouldBeNull();
    }

    private static void ThenAssignedWithParties(Guid id, Employee currentUser, Employee assignee)
    {
        var order = StateCommandHandlerSteps.RequireOrder(id);
        order.Title.ShouldBe(order.Title);
        order.Description.ShouldBe(order.Description);
        order.Creator.ShouldBe(currentUser);
        order.Assignee.ShouldBe(assignee);
        order.Status.ShouldBe(WorkOrderStatus.Assigned);
        order.AssignedDate.ShouldBe(TestHost.TestTime.DateTime);
    }
}
