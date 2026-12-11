using ClearMeasure.Bootcamp.Core.FeatureFlags;
using ClearMeasure.Bootcamp.Core.Services;

namespace ClearMeasure.Bootcamp.Core.Model.StateCommands;

/// <summary>
/// The assignee marks an In Progress work order as waiting on a vendor. The status stays In Progress;
/// only <see cref="WorkOrder.WaitingOnVendorSince"/> is set.
/// </summary>
[RequiresFeature(FeatureFlagNames.WaitingOnVendor)]
public record InProgressToWaitingOnVendorCommand(WorkOrder WorkOrder, Employee CurrentUser)
: StateCommandBase(WorkOrder, CurrentUser)
{
    public const string Name = "Wait on vendor";

    /// <summary>The optional vendor the work order waits on; null when no vendor was picked.</summary>
    public Guid? VendorId { get; init; }

    public override WorkOrderStatus GetBeginStatus()
    {
        return WorkOrderStatus.InProgress;
    }

    protected override WorkOrderStatus GetEndStatus()
    {
        return WorkOrderStatus.InProgress;
    }

    protected override bool UserCanExecute(Employee currentUser)
    {
        return currentUser == WorkOrder.Assignee;
    }

    protected override bool IsAllowedInCurrentState() => WorkOrder.WaitingOnVendorSince == null;

    protected override void OnExecute(StateCommandContext context)
    {
        WorkOrder.WaitingOnVendorSince = context.CurrentDateTime;
        WorkOrder.VendorId = VendorId;
        base.OnExecute(context);
    }

    public override string TransitionVerbPresentTense => Name;

    public override string TransitionVerbPastTense => "Waiting on vendor";
}
