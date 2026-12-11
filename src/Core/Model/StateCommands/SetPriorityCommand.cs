using ClearMeasure.Bootcamp.Core.Services;

namespace ClearMeasure.Bootcamp.Core.Model.StateCommands;

/// <summary>
/// Sets <see cref="WorkOrder.Priority"/> on an existing work order without changing its status.
/// Deliberately not a member of <see cref="ClearMeasure.Bootcamp.Core.Services.Impl.StateCommandList"/>:
/// only the bulk-action service constructs it, so the manage page and the status-verb dropdowns are
/// unchanged. An order in a terminal status (Complete, Cancelled) is not valid — the manage page
/// treats the same orders as read-only — so a bulk priority change skips and counts them.
/// </summary>
public record SetPriorityCommand(WorkOrder WorkOrder, Employee CurrentUser, WorkOrderPriority Priority) :
    StateCommandBase(WorkOrder, CurrentUser)
{
    public const string Name = "SetPriority";

    /// <summary>Priority changes do not transition: the begin status is the order's current status.</summary>
    public override WorkOrderStatus GetBeginStatus() => WorkOrder.Status;

    protected override WorkOrderStatus GetEndStatus() => WorkOrder.Status;

    /// <summary>Anyone signed in may set the priority of an open work order.</summary>
    protected override bool UserCanExecute(Employee currentUser) => true;

    /// <summary>
    /// A priority change never cancels, so it is never destructive. Overridden with a constant
    /// because the default consults <see cref="GetEndStatus"/>, which needs the loaded order — and a
    /// wire-consumer round trip deserializes the command before the order exists.
    /// </summary>
    public override CommandRole Role => CommandRole.Secondary;

    protected override bool IsAllowedInCurrentState() =>
        !WorkOrder.Status.Equals(WorkOrderStatus.Complete) &&
        !WorkOrder.Status.Equals(WorkOrderStatus.Cancelled);

    public override string TransitionVerbPresentTense => Name;

    public override string TransitionVerbPastTense => "Set priority of";

    protected override void OnExecute(StateCommandContext context)
    {
        WorkOrder.Priority = Priority;
        base.OnExecute(context);
    }
}
