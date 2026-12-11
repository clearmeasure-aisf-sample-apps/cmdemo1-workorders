using ClearMeasure.Bootcamp.Core.Model;
using ClearMeasure.Bootcamp.Core.Model.StateCommands;
using ClearMeasure.Bootcamp.UnitTests.TestSupport;
using Shouldly;

namespace ClearMeasure.Bootcamp.UnitTests.Core.Model.StateCommands;

[TestFixture]
public class CloneWorkOrderCommandTests
{
    private static readonly DateTime Now = new(2026, 6, 1, 9, 30, 0, DateTimeKind.Utc);
    private Employee _creator = null!;
    private Employee _assignee = null!;
    private WorkOrder _source = null!;
    private WorkOrder _clone = null!;

    [SetUp]
    public void SetUp()
    {
        _creator = EmployeeBuilder.Create("creator1").WithFirstName("C").WithLastName("One")
            .WithEmail("c@test.com").Build();
        _assignee = EmployeeBuilder.Create("assignee1").WithFirstName("A").WithLastName("One")
            .WithEmail("a@test.com").Build();
        _source = WorkOrderBuilder.Create()
            .WithId(Guid.NewGuid())
            .WithNumber("WO-SRC")
            .WithTitle("Replace filters")
            .WithDescription("Quarterly HVAC filter replacement")
            .InRoom("B-204")
            .CreatedBy(_creator)
            .AssignedTo(_assignee)
            .WithStatus(WorkOrderStatus.Assigned)
            .CreatedAt(new DateTime(2025, 1, 1, 8, 0, 0, DateTimeKind.Utc))
            .AssignedAt(new DateTime(2025, 1, 2, 8, 0, 0, DateTimeKind.Utc))
            .CompletedAt(new DateTime(2025, 1, 3, 8, 0, 0, DateTimeKind.Utc))
            .WaitingOnVendorSince(new DateTime(2025, 1, 4, 8, 0, 0, DateTimeKind.Utc))
            .Build();
        _clone = CloneWorkOrderCommand.CreateClone(_source, _creator, "WO-CLONE", Now);
    }

    [Test]
    public void CloneWorkOrderCommand_ShouldCopyTitleDescriptionRoom()
    {
        var clone = _clone;

        clone.Title.ShouldBe(_source.Title);
        clone.Description.ShouldBe(_source.Description);
        clone.RoomNumber.ShouldBe(_source.RoomNumber);
    }

    [Test]
    public void CloneWorkOrderCommand_ShouldSetStatusToDraft()
    {
        var clone = _clone;

        clone.Status.ShouldBe(WorkOrderStatus.Draft);
        clone.Creator.ShouldBe(_creator);
    }

    [Test]
    public void CloneWorkOrderCommand_ShouldGenerateNewNumber()
    {
        var clone = _clone;

        clone.Number.ShouldBe("WO-CLONE");
        clone.Number.ShouldNotBe(_source.Number);
    }

    [Test]
    public void CloneWorkOrderCommand_ShouldClearAssigneeAndDates()
    {
        var clone = _clone;

        clone.Assignee.ShouldBeNull();
        clone.AssignedDate.ShouldBeNull();
        clone.CompletedDate.ShouldBeNull();
        clone.WaitingOnVendorSince.ShouldBeNull();
        clone.CreatedDate.ShouldBe(Now);
    }

    [Test]
    public void CloneWorkOrderCommand_ShouldNotModifySource()
    {
        _source.Status.ShouldBe(WorkOrderStatus.Assigned);
        _source.Assignee.ShouldBe(_assignee);
        _source.Number.ShouldBe("WO-SRC");
    }

    [Test]
    public void CloneWorkOrderResult_ShouldReportTheNewNumber_WhenCreated()
    {
        var result = CloneWorkOrderResult.Created(_clone);

        result.Success.ShouldBeTrue();
        result.Message.ShouldContain("WO-CLONE");
    }

    [Test]
    public void CloneWorkOrderResult_ShouldCarryNoWorkOrder_WhenFailed()
    {
        var result = CloneWorkOrderResult.Failed("nope");

        result.Success.ShouldBeFalse();
        result.WorkOrder.ShouldBeNull();
    }

}
