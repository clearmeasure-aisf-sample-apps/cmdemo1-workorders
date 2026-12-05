namespace ClearMeasure.Bootcamp.Core.Model;

/// <summary>
/// Audits a persisted <see cref="WorkOrderStatusChange"/> history: reports, in human-readable form, every
/// way the rows fail to form a complete, unbroken chain from <see cref="WorkOrderStatus.None"/> or
/// <see cref="WorkOrderStatus.Draft"/> up to the work order's current status.
/// </summary>
public static class StatusHistoryAudit
{
    /// <summary>
    /// Orders <paramref name="history"/> by <see cref="WorkOrderStatusChange.ChangedDate"/> and returns one
    /// message per audit gap, or an empty list when the history is a complete, consistent chain ending at
    /// <paramref name="currentStatus"/>.
    /// </summary>
    public static IReadOnlyList<string> FindGaps(WorkOrderStatus currentStatus, IEnumerable<WorkOrderStatusChange> history)
    {
        var ordered = history.OrderBy(change => change.ChangedDate).ToList();
        var gaps = FirstGaps(ordered.FirstOrDefault()).ToList();
        gaps.AddRange(ordered.SelectMany(EntryGaps));
        gaps.AddRange(ChainGaps(ordered));
        gaps.AddRange(LastGaps(ordered.LastOrDefault(), currentStatus));
        return gaps;
    }

    private static IReadOnlyList<string> FirstGaps(WorkOrderStatusChange? first)
    {
        if (first is null || AllowedStart(first.FromStatus))
        {
            return [];
        }

        return [$"First history entry does not start from None or Draft (it starts from {first.FromStatus.Display})."];
    }

    private static bool AllowedStart(WorkOrderStatus fromStatus) =>
        fromStatus == WorkOrderStatus.None || fromStatus == WorkOrderStatus.Draft;

    private static IReadOnlyList<string> EntryGaps(WorkOrderStatusChange change)
    {
        var gaps = new List<string>();
        if (SelfGap(change) is { } selfGap)
        {
            gaps.Add(selfGap);
        }

        if (ActorGap(change) is { } actorGap)
        {
            gaps.Add(actorGap);
        }

        return gaps;
    }

    private static string? SelfGap(WorkOrderStatusChange change) =>
        change.FromStatus == change.ToStatus
            ? $"Entry on {change.ChangedDate:yyyy-MM-dd HH:mm:ss} records no status change (From and To are both {change.FromStatus.Display})."
            : null;

    private static string? ActorGap(WorkOrderStatusChange change) =>
        change.ChangedById == Guid.Empty
            ? $"Entry on {change.ChangedDate:yyyy-MM-dd HH:mm:ss} has no employee recorded (ChangedById is empty)."
            : null;

    private static IReadOnlyList<string> ChainGaps(IReadOnlyList<WorkOrderStatusChange> ordered)
    {
        var gaps = new List<string>();
        for (var index = 1; index < ordered.Count; index++)
        {
            var previous = ordered[index - 1];
            var current = ordered[index];
            if (current.FromStatus != previous.ToStatus)
            {
                gaps.Add($"History chain is broken: entry on {current.ChangedDate:yyyy-MM-dd HH:mm:ss} starts from "
                         + $"{current.FromStatus.Display} but the previous entry ended at {previous.ToStatus.Display}.");
            }
        }

        return gaps;
    }

    private static IReadOnlyList<string> LastGaps(WorkOrderStatusChange? last, WorkOrderStatus currentStatus)
    {
        if (last is null || last.ToStatus == currentStatus)
        {
            return [];
        }

        return [$"Last history entry ends at {last.ToStatus.Display} but the work order is currently {currentStatus.Display}."];
    }
}
