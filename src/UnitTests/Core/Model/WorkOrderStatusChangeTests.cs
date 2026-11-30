using ClearMeasure.Bootcamp.Core.Model;
using Shouldly;

namespace ClearMeasure.Bootcamp.UnitTests.Core.Model;

[TestFixture]
public class WorkOrderStatusChangeTests
{
    [Test]
    public void ShouldDefaultToNone_OnFreshConstruction_FromStatusAndToStatusAreWorkOrderStatusNone()
    {
        var change = new WorkOrderStatusChange();

        change.FromStatus.ShouldBe(WorkOrderStatus.None);
        change.ToStatus.ShouldBe(WorkOrderStatus.None);
    }

    [Test]
    public void ShouldPreserveExplicitValues_WhenObjectInitializerSetsFromStatusAndToStatus_FromStatusAndToStatusMatchInitializerValues()
    {
        var change = new WorkOrderStatusChange
        {
            WorkOrderId = Guid.NewGuid(),
            ChangedById = Guid.NewGuid(),
            ChangedDate = new DateTime(2024, 1, 1, 12, 0, 0, DateTimeKind.Utc),
            FromStatus = WorkOrderStatus.Draft,
            ToStatus = WorkOrderStatus.InProgress
        };

        change.FromStatus.ShouldBe(WorkOrderStatus.Draft);
        change.ToStatus.ShouldBe(WorkOrderStatus.InProgress);
    }
}
