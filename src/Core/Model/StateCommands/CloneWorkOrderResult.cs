namespace ClearMeasure.Bootcamp.Core.Model.StateCommands;

/// <summary>Outcome of <see cref="CloneWorkOrderCommand"/>: the new Draft, or why none was created.</summary>
public record CloneWorkOrderResult(bool Success, string Message, WorkOrder? WorkOrder)
{
    /// <summary>A clone that was not created, and why.</summary>
    public static CloneWorkOrderResult Failed(string message) => new(false, message, null);

    /// <summary>The clone was saved as <paramref name="workOrder"/>.</summary>
    public static CloneWorkOrderResult Created(WorkOrder workOrder) =>
        new(true, $"Cloned into work order {workOrder.Number}.", workOrder);
}
