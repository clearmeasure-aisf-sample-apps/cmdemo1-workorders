using ClearMeasure.Bootcamp.Core.Model;
using ClearMeasure.Bootcamp.UnitTests;
using Shouldly;

namespace ClearMeasure.Bootcamp.UnitTests.Core.Model;

[TestFixture]
public class StatusHistoryAuditTests
{
    private static readonly DateTime T1 = new(2025, 1, 1, 9, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime T2 = T1.AddDays(1);
    private static readonly DateTime T3 = T1.AddDays(2);

    private static WorkOrderStatusChange Change(WorkOrderStatus from, WorkOrderStatus to, DateTime when, Employee? actor = null) =>
        ObjectMother.StatusChange(from, to, actor, when);

    [Test]
    public void FindGaps_EmptyHistory_ReturnsNoGaps()
    {
        StatusHistoryAudit.FindGaps(WorkOrderStatus.Draft, []).ShouldBeEmpty();
    }

    [Test]
    public void FindGaps_CleanChain_ReturnsNoGaps()
    {
        var actor = ObjectMother.Employee("actor");
        WorkOrderStatusChange[] history =
        [
            Change(WorkOrderStatus.Draft, WorkOrderStatus.Assigned, T1, actor),
            Change(WorkOrderStatus.Assigned, WorkOrderStatus.InProgress, T2, actor),
            Change(WorkOrderStatus.InProgress, WorkOrderStatus.Complete, T3, actor)
        ];

        StatusHistoryAudit.FindGaps(WorkOrderStatus.Complete, history).ShouldBeEmpty();
    }

    [Test]
    public void FindGaps_UnorderedInput_OrdersByChangedDate()
    {
        var actor = ObjectMother.Employee("actor");
        WorkOrderStatusChange[] history =
        [
            Change(WorkOrderStatus.Assigned, WorkOrderStatus.Complete, T3, actor),
            Change(WorkOrderStatus.Draft, WorkOrderStatus.Assigned, T1, actor)
        ];

        StatusHistoryAudit.FindGaps(WorkOrderStatus.Complete, history.Reverse().ToArray()).ShouldBeEmpty();
    }

    [Test]
    public void FindGaps_BrokenChain_ReportsChainGap()
    {
        WorkOrderStatusChange[] history =
        [
            Change(WorkOrderStatus.Draft, WorkOrderStatus.Assigned, T1),
            Change(WorkOrderStatus.InProgress, WorkOrderStatus.Complete, T2)
        ];

        var gaps = StatusHistoryAudit.FindGaps(WorkOrderStatus.Complete, history);

        gaps.ShouldContain(gap => gap.Contains("History chain is broken"));
        gaps.ShouldContain(gap => gap.Contains("starts from In Progress but the previous entry ended at Assigned"));
    }

    [Test]
    public void FindGaps_FirstEntryNotFromNoneOrDraft_ReportsGap()
    {
        WorkOrderStatusChange[] history =
        [
            Change(WorkOrderStatus.Assigned, WorkOrderStatus.InProgress, T1)
        ];

        var gaps = StatusHistoryAudit.FindGaps(WorkOrderStatus.InProgress, history);

        gaps.ShouldContain(gap => gap.Contains("does not start from None or Draft"));
        gaps.ShouldContain(gap => gap.Contains("it starts from Assigned"));
    }

    [Test]
    public void FindGaps_LastToStatusDiffersFromCurrent_ReportsGap()
    {
        WorkOrderStatusChange[] history =
        [
            Change(WorkOrderStatus.Draft, WorkOrderStatus.Assigned, T1)
        ];

        var gaps = StatusHistoryAudit.FindGaps(WorkOrderStatus.Complete, history);

        gaps.ShouldContain(gap => gap.Contains("ends at Assigned but the work order is currently Complete"));
    }

    [Test]
    public void FindGaps_EntryWithSameFromAndTo_ReportsGap()
    {
        WorkOrderStatusChange[] history =
        [
            Change(WorkOrderStatus.Draft, WorkOrderStatus.Draft, T1)
        ];

        var gaps = StatusHistoryAudit.FindGaps(WorkOrderStatus.Draft, history);

        gaps.ShouldContain(gap => gap.Contains("records no status change"));
        gaps.ShouldContain(gap => gap.Contains("both Draft"));
    }

    [Test]
    public void FindGaps_EntryWithEmptyChangedById_ReportsGap()
    {
        WorkOrderStatusChange[] history =
        [
            Change(WorkOrderStatus.Draft, WorkOrderStatus.Assigned, T2)
        ];

        var gaps = StatusHistoryAudit.FindGaps(WorkOrderStatus.Assigned, history);

        gaps.ShouldContain(gap => gap.Contains("has no employee recorded"));
    }

    [Test]
    public void FindGaps_MultipleGaps_ReportsEveryGap()
    {
        var actor = ObjectMother.Employee("actor");
        WorkOrderStatusChange[] history =
        [
            // First entry: disallowed start (Assigned), From == To, and no recorded actor: three gaps.
            Change(WorkOrderStatus.Assigned, WorkOrderStatus.Assigned, T1),
            // Second entry: broken chain (starts from InProgress after Assigned ended)
            Change(WorkOrderStatus.InProgress, WorkOrderStatus.Complete, T2, actor)
        ];

        // Three entry gaps + one chain gap + one final-status gap (Complete vs current InProgress).
        var gaps = StatusHistoryAudit.FindGaps(WorkOrderStatus.InProgress, history);

        gaps.Count.ShouldBe(5);
        gaps.ShouldContain(gap => gap.Contains("does not start from None or Draft"));
        gaps.ShouldContain(gap => gap.Contains("records no status change"));
        gaps.ShouldContain(gap => gap.Contains("has no employee recorded"));
        gaps.ShouldContain(gap => gap.Contains("History chain is broken"));
        gaps.ShouldContain(gap => gap.Contains("is currently In Progress"));
    }
}
