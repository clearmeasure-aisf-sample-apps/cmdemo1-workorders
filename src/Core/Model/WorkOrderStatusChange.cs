namespace ClearMeasure.Bootcamp.Core.Model;

public class WorkOrderStatusChange : EntityBase<WorkOrderStatusChange>
{
    public override Guid Id { get; set; }

    public Guid WorkOrderId { get; init; }

    /// <summary>
    /// Status before the change. No previous status is represented by <see cref="WorkOrderStatus.None"/>.
    /// </summary>
    public WorkOrderStatus FromStatus { get; init; } = WorkOrderStatus.None;

    /// <summary>
    /// Status after the change. No previous status is represented by <see cref="WorkOrderStatus.None"/>.
    /// </summary>
    public WorkOrderStatus ToStatus { get; init; } = WorkOrderStatus.None;

    public Guid ChangedById { get; init; }

    public Employee? ChangedBy { get; init; }

    public DateTime ChangedDate { get; init; }

    /// <summary>
    /// Reason recorded for this change. Set when a work order is shelved; null for every other transition.
    /// </summary>
    public string? Reason { get; init; }
}
