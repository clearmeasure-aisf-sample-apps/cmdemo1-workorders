using ClearMeasure.Bootcamp.Core.Model.Events;
using ClearMeasure.Bootcamp.Core.Services;

namespace ClearMeasure.Bootcamp.Core.Model.StateCommands;

public abstract record StateCommandBase(WorkOrder WorkOrder, Employee CurrentUser) : IStateCommand
{
    public abstract WorkOrderStatus GetBeginStatus();
    protected abstract WorkOrderStatus GetEndStatus();
    protected abstract bool UserCanExecute(Employee currentUser);
    public abstract string TransitionVerbPresentTense { get; }
    public abstract string TransitionVerbPastTense { get; }

    /// <summary>
    /// Cancel commands are destructive; everything else is secondary unless a forward command overrides.
    /// </summary>
    public virtual CommandRole Role =>
        GetEndStatus() == WorkOrderStatus.Cancelled
            ? CommandRole.Destructive
            : CommandRole.Secondary;

    public IStateTransitionEvent? StateTransitionEvent { get; protected set; }

    public bool IsValid()
    {
        var beginStatusMatches = WorkOrder.Status == GetBeginStatus();
        var currentUserIsCorrectRole = UserCanExecute(CurrentUser);
        return beginStatusMatches && currentUserIsCorrectRole && IsAllowedInCurrentState();
    }

    /// <summary>
    /// Extra precondition beyond the begin status and the user's role (for example a sub-state of
    /// In Progress). Defaults to <c>true</c>.
    /// </summary>
    protected virtual bool IsAllowedInCurrentState() => true;

    public bool Matches(string commandName)
    {
        return TransitionVerbPresentTense == commandName;
    }

    /// <summary>
    /// Runs the command: rejects it with <see cref="InvalidOperationException"/> when
    /// <see cref="IsValid"/> is false, otherwise delegates to <see cref="OnExecute"/>. Non-virtual so a
    /// command deserialized from the client cannot bypass the validity guard.
    /// </summary>
    public void Execute(StateCommandContext context)
    {
        if (!IsValid())
        {
            throw new InvalidOperationException(
                $"Command '{TransitionVerbPresentTense}' is not valid for work order {WorkOrder.Number} in status {WorkOrder.Status}.");
        }

        OnExecute(context);
    }

    /// <summary>
    /// Performs the state transition after the validity guard in <see cref="Execute"/> has passed.
    /// </summary>
    protected virtual void OnExecute(StateCommandContext context)
    {
        WorkOrder.ChangeStatus(GetEndStatus());
    }
}
