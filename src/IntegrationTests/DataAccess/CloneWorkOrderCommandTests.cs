using ClearMeasure.Bootcamp.Core;
using ClearMeasure.Bootcamp.Core.Model;
using ClearMeasure.Bootcamp.Core.Model.StateCommands;
using ClearMeasure.Bootcamp.UnitTests.TestSupport;
using Microsoft.EntityFrameworkCore;
using Shouldly;

namespace ClearMeasure.Bootcamp.IntegrationTests.DataAccess;

[TestFixture]
public class CloneWorkOrderCommandTests : IntegratedTestBase
{
    [Test]
    public async Task CloneWorkOrderCommand_ShouldPersistClonedWorkOrder()
    {
        var (creator, source) = await GivenAssignedWorkOrderAsync();

        var result = await TestHost.GetRequiredService<IBus>()
            .Send(new CloneWorkOrderCommand(source.Id, creator.Id));

        result.Success.ShouldBeTrue();
        await using var context = TestHost.GetRequiredService<DbContext>();
        var clone = await context.Set<WorkOrder>()
            .Include(w => w.Creator).Include(w => w.Assignee)
            .SingleAsync(w => w.Id == result.WorkOrder!.Id);
        clone.Title.ShouldBe(source.Title);
        clone.Description.ShouldBe(source.Description);
        clone.RoomNumber.ShouldBe(source.RoomNumber);
        clone.Status.ShouldBe(WorkOrderStatus.Draft);
        clone.Number.ShouldNotBe(source.Number);
        clone.Creator.ShouldBe(creator);
        clone.Assignee.ShouldBeNull();
        clone.AssignedDate.ShouldBeNull();
        clone.CompletedDate.ShouldBeNull();
        clone.CreatedDate.ShouldNotBeNull();
    }

    [Test]
    public async Task CloneWorkOrderCommand_ShouldNotModifySourceWorkOrder()
    {
        var (creator, source) = await GivenAssignedWorkOrderAsync();

        await TestHost.GetRequiredService<IBus>().Send(new CloneWorkOrderCommand(source.Id, creator.Id));

        await using var context = TestHost.GetRequiredService<DbContext>();
        var unchanged = await context.Set<WorkOrder>()
            .Include(w => w.Creator).Include(w => w.Assignee)
            .SingleAsync(w => w.Id == source.Id);
        unchanged.Number.ShouldBe(source.Number);
        unchanged.Title.ShouldBe(source.Title);
        unchanged.Description.ShouldBe(source.Description);
        unchanged.RoomNumber.ShouldBe(source.RoomNumber);
        unchanged.Status.ShouldBe(WorkOrderStatus.Assigned);
        unchanged.Assignee.ShouldBe(source.Assignee);
        unchanged.AssignedDate.ShouldBe(source.AssignedDate);
    }

    [Test]
    public async Task CloneWorkOrderCommand_ShouldFail_WhenSourceIsMissing()
    {
        var (creator, _) = await GivenAssignedWorkOrderAsync();

        var result = await TestHost.GetRequiredService<IBus>()
            .Send(new CloneWorkOrderCommand(Guid.NewGuid(), creator.Id));

        result.Success.ShouldBeFalse();
    }

    [Test]
    public async Task CloneWorkOrderCommand_ShouldFail_WhenCreatorIsMissing()
    {
        var (_, source) = await GivenAssignedWorkOrderAsync();

        var result = await TestHost.GetRequiredService<IBus>()
            .Send(new CloneWorkOrderCommand(source.Id, Guid.NewGuid()));

        result.Success.ShouldBeFalse();
    }

    private static async Task<(Employee Creator, WorkOrder Source)> GivenAssignedWorkOrderAsync()
    {
        var creator = EmployeeBuilder.Create(TestData.UserName("creator"))
            .WithFirstName("Clone").WithLastName("Creator").WithEmail("creator@example.com").Build();
        var assignee = EmployeeBuilder.Create(TestData.UserName("assignee"))
            .WithFirstName("Clone").WithLastName("Assignee").WithEmail("assignee@example.com").Build();
        var source = WorkOrderBuilder.Create()
            .WithNumber(TestData.Number("C"))
            .WithTitle("Replace filters")
            .WithDescription("Quarterly HVAC filter replacement")
            .InRoom("B-204")
            .CreatedBy(creator)
            .AssignedTo(assignee)
            .WithStatus(WorkOrderStatus.Assigned)
            .CreatedAt(new DateTime(2025, 1, 1, 8, 0, 0, DateTimeKind.Utc))
            .AssignedAt(new DateTime(2025, 1, 2, 8, 0, 0, DateTimeKind.Utc))
            .Build();

        await using var context = TestHost.GetRequiredService<DbContext>();
        context.AddRange(creator, assignee, source);
        await context.SaveChangesAsync();
        return (creator, source);
    }
}
