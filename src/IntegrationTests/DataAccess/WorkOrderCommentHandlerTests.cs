using ClearMeasure.Bootcamp.Core;
using ClearMeasure.Bootcamp.Core.Model;
using ClearMeasure.Bootcamp.Core.Model.StateCommands;
using ClearMeasure.Bootcamp.Core.Queries;
using ClearMeasure.Bootcamp.UnitTests.TestSupport;
using Microsoft.EntityFrameworkCore;
using Shouldly;

// Comment-thread persistence coverage: command, query, ordering, and cascade delete.

namespace ClearMeasure.Bootcamp.IntegrationTests.DataAccess;

[TestFixture]
public class WorkOrderCommentHandlerTests : IntegratedTestBase
{
    private static async Task<(Employee Author, WorkOrder WorkOrder)> GivenWorkOrderAsync(string name)
    {
        var author = EmployeeBuilder.Create(TestData.UserName(name))
            .WithFirstName("Comment").WithLastName(name).WithEmail($"{name}@example.com").Build();
        var workOrder = WorkOrderBuilder.Create().WithNumber(TestData.Number("A")).CreatedBy(author).Build();
        await using var context = TestHost.GetRequiredService<DbContext>();
        context.Add(author);
        context.Add(workOrder);
        await context.SaveChangesAsync();
        return (author, workOrder);
    }

    [Test]
    public async Task AddWorkOrderCommentCommand_ShouldPersistComment()
    {
        var (author, workOrder) = await GivenWorkOrderAsync("adder");
        var bus = TestHost.GetRequiredService<IBus>();

        var comment = await bus.Send(new AddWorkOrderCommentCommand(workOrder.Id, author.Id, "  first look  "));

        comment.Id.ShouldNotBe(Guid.Empty);
        comment.Text.ShouldBe("first look");
        await using var context = TestHost.GetRequiredService<DbContext>();
        var persisted = context.Set<WorkOrderComment>().SingleOrDefault(c => c.Id == comment.Id);
        persisted.ShouldNotBeNull();
        persisted.WorkOrderId.ShouldBe(workOrder.Id);
        persisted.AuthorEmployeeId.ShouldBe(author.Id);
        persisted.Text.ShouldBe("first look");
    }

    [Test]
    public async Task WorkOrderCommentsQuery_ShouldReturnThreadOldestFirstWithAuthor()
    {
        var (author, workOrder) = await GivenWorkOrderAsync("threader");
        var created = new DateTime(2026, 1, 1, 12, 0, 0, DateTimeKind.Utc);
        await using (var context = TestHost.GetRequiredService<DbContext>())
        {
            context.AddRange(
                new WorkOrderComment { WorkOrderId = workOrder.Id, AuthorEmployeeId = author.Id, Text = "second", CreatedDate = created.AddSeconds(1) },
                new WorkOrderComment { WorkOrderId = workOrder.Id, AuthorEmployeeId = author.Id, Text = "first", CreatedDate = created },
                new WorkOrderComment { WorkOrderId = workOrder.Id, AuthorEmployeeId = author.Id, Text = "third", CreatedDate = created.AddSeconds(2) });
            await context.SaveChangesAsync();
        }

        var bus = TestHost.GetRequiredService<IBus>();
        var comments = await bus.Send(new WorkOrderCommentsQuery(workOrder.Id));

        comments.Length.ShouldBe(3);
        comments.Select(c => c.Text).ShouldBe(["first", "second", "third"], ignoreOrder: false);
        comments.ShouldAllBe(c => c.Author != null && c.Author.Id == author.Id);
    }

    [Test]
    public async Task WorkOrderCommentsQuery_ShouldReturnEmptyWhenNoComments()
    {
        var (_, workOrder) = await GivenWorkOrderAsync("quiet");
        var bus = TestHost.GetRequiredService<IBus>();

        var comments = await bus.Send(new WorkOrderCommentsQuery(workOrder.Id));

        comments.ShouldBeEmpty();
    }

    [Test]
    public async Task WorkOrderCommentsQuery_ShouldNotReturnCommentsOfOtherWorkOrders()
    {
        var (author, workOrderA) = await GivenWorkOrderAsync("keeper");
        var (_, workOrderB) = await GivenWorkOrderAsync("other");
        await using (var context = TestHost.GetRequiredService<DbContext>())
        {
            context.Add(new WorkOrderComment { WorkOrderId = workOrderB.Id, AuthorEmployeeId = author.Id, Text = "elsewhere", CreatedDate = DateTime.UtcNow });
            await context.SaveChangesAsync();
        }

        var bus = TestHost.GetRequiredService<IBus>();

        (await bus.Send(new WorkOrderCommentsQuery(workOrderA.Id))).ShouldBeEmpty();
        (await bus.Send(new WorkOrderCommentsQuery(workOrderB.Id))).Length.ShouldBe(1);
    }

    [Test]
    public async Task DeleteWorkOrder_ShouldCascadeDeleteItsComments()
    {
        var (author, workOrder) = await GivenWorkOrderAsync("deleter");
        await using (var context = TestHost.GetRequiredService<DbContext>())
        {
            context.Add(new WorkOrderComment { WorkOrderId = workOrder.Id, AuthorEmployeeId = author.Id, Text = "doomed", CreatedDate = DateTime.UtcNow });
            await context.SaveChangesAsync();
        }

        await using (var context = TestHost.GetRequiredService<DbContext>())
        {
            var tracked = context.Set<WorkOrder>().Single(w => w.Id == workOrder.Id);
            context.Remove(tracked);
            await context.SaveChangesAsync();
        }

        await using (var context = TestHost.GetRequiredService<DbContext>())
        {
            context.Set<WorkOrderComment>().ShouldNotContain(c => c.WorkOrderId == workOrder.Id);
        }
    }
}
