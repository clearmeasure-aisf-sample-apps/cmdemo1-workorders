namespace ClearMeasure.Bootcamp.Core.Queries;

/// <summary>
/// One vendor with the number of work orders currently waiting on it.
/// </summary>
/// <param name="VendorId">The vendor.</param>
/// <param name="WaitingWorkOrderCount">Work orders In Progress and waiting on this vendor.</param>
public record VendorPendingWorkOrderCount(Guid VendorId, int WaitingWorkOrderCount);