using ClearMeasure.Bootcamp.UI.Shared.Models;

namespace ClearMeasure.Bootcamp.UI.Uno.Services;

/// <summary>In-app event bus notifying shell and pages when work orders change.</summary>
public sealed class WorkOrderChangeHub
{
    /// <summary>Raised when a work order state command succeeds.</summary>
    public event Action<WorkOrderChangedEvent>? WorkOrderChanged;

    /// <summary>Notifies all subscribers of a completed work order change.</summary>
    public void Publish(WorkOrderChangedEvent changed) => WorkOrderChanged?.Invoke(changed);
}
