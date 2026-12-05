using ClearMeasure.Bootcamp.Core.Model.Events;
using ClearMeasure.Bootcamp.Core.Services;

namespace ClearMeasure.Bootcamp.Core.Model.StateCommands;

public record DraftToAssignedCommand(WorkOrder WorkOrder, Employee CurrentUser)
    : StateCommandBase(WorkOrder, CurrentUser)
{
    public const string Name = "Assign";

    public override WorkOrderStatus GetBeginStatus()
    {
        return WorkOrderStatus.Draft;
    }

    protected override WorkOrderStatus GetEndStatus()
    {
        return WorkOrderStatus.Assigned;
    }

    public override string TransitionVerbPresentTense => Name;

    public override string TransitionVerbPastTense => "Assigned";

    public override CommandRole Role => CommandRole.Forward;

    protected override void OnExecute(StateCommandContext context)
    {
        EnsureAssigneePresent();
        WorkOrder.AssignedDate = context.CurrentDateTime;
        base.OnExecute(context);

        StateTransitionEvent = BotAssignmentEvent() ?? StateTransitionEvent;
    }

    private WorkOrderAssignedToBotEvent? BotAssignmentEvent()
        => WorkOrder.Assignee is { } assignee ? BotEventFor(assignee) : null;

    private WorkOrderAssignedToBotEvent? BotEventFor(Employee assignee)
        => assignee.IsBot() ? new WorkOrderAssignedToBotEvent(NumberOrEmpty(), assignee.Id) : null;

    private string NumberOrEmpty() => WorkOrder.Number ?? string.Empty;

    protected override bool UserCanExecute(Employee currentUser)
    {
        return currentUser == WorkOrder.Creator;
    }

    /// <summary>Rejects Assign when the work order has no assignee.</summary>
    private void EnsureAssigneePresent()
    {
        if (WorkOrder.Assignee is null)
        {
            throw new InvalidOperationException("A draft cannot be assigned without an assignee.");
        }
    }
}
