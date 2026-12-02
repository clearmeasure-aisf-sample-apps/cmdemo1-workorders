using ClearMeasure.Bootcamp.Core.Model;
using ClearMeasure.Bootcamp.Core.Model.StateCommands;

namespace ClearMeasure.Bootcamp.Core.Services.Impl;

/// <summary>
/// The work-order state machine's command factory: builds the candidate <see cref="IStateCommand"/>s for one
/// work order and one user, and keeps the ones the guard allows. A command is valid when its begin status
/// matches <see cref="WorkOrder.Status"/>, <paramref name="currentUser"/> is the actor that command permits
/// (creator or assignee), and its extra precondition holds (for example the In Progress sub-state); see
/// <see cref="StateCommandBase.IsValid"/>.
/// </summary>
/// <remarks>
/// Validity covers state and actor only. A valid command may still need data set on the work order first,
/// for example an <see cref="WorkOrder.Assignee"/> for <see cref="DraftToAssignedCommand"/>.
/// </remarks>
public class StateCommandList
{
    /// <summary>
    /// The commands <paramref name="currentUser"/> may run on <paramref name="workOrder"/> right now, in
    /// <see cref="GetAllStateCommands"/> order. Drives both the manage page's buttons and command dispatch.
    /// </summary>
    /// <param name="workOrder">The work order the commands would act on.</param>
    /// <param name="currentUser">The employee the commands would run as.</param>
    /// <returns>The valid commands; empty when the work order is in a terminal status or the user is neither
    /// its creator nor its assignee.</returns>
    public IStateCommand[] GetValidStateCommands(WorkOrder workOrder, Employee currentUser)
    {
        var commands = new List<IStateCommand>(
            GetAllStateCommands(workOrder, currentUser));
        commands.RemoveAll(obj => !obj.IsValid());

        return commands.ToArray();
    }

    /// <summary>
    /// Every command of the state machine for <paramref name="workOrder"/> and <paramref name="currentUser"/>,
    /// valid or not, in a fixed order: Save, Assign, Begin, Wait on vendor, Resume, Shelve, Complete, the two
    /// In Progress cancels, then Cancel from Assigned.
    /// </summary>
    /// <param name="workOrder">The work order the commands would act on.</param>
    /// <param name="currentUser">The employee the commands would run as.</param>
    /// <returns>One instance of each of the ten state commands, no filtering applied.</returns>
    /// <remarks>
    /// Virtual so a caller can extend the machine with extra commands without changing the guard in
    /// <see cref="GetValidStateCommands"/>.
    /// </remarks>
    public virtual IStateCommand[] GetAllStateCommands(WorkOrder workOrder, Employee currentUser)
    {
        var commands = new List<IStateCommand>
        {
            new SaveDraftCommand(workOrder, currentUser),
            new DraftToAssignedCommand(workOrder, currentUser),
            new AssignedToInProgressCommand(workOrder, currentUser),
            new InProgressToWaitingOnVendorCommand(workOrder, currentUser),
            new WaitingOnVendorToInProgressCommand(workOrder, currentUser),
            new InProgressToAssignedCommand(workOrder, currentUser),
            new InProgressToCompleteCommand(workOrder, currentUser),
            new InProgressToCancelledCommand(workOrder, currentUser),
            new WaitingOnVendorToCancelledCommand(workOrder, currentUser),
            new AssignedToCancelledCommand(workOrder, currentUser)
        };

        return commands.ToArray();
    }

    /// <summary>
    /// The valid command whose present-tense verb is <paramref name="name"/> (for example "Assign", "Begin",
    /// "Shelve" or "Cancel"), for dispatching a verb the user chose.
    /// </summary>
    /// <param name="order">The work order the command acts on.</param>
    /// <param name="currentUser">The employee the command runs as.</param>
    /// <param name="name">The verb matched by <see cref="IStateCommand.Matches"/>.</param>
    /// <returns>The one command that matches and is valid.</returns>
    /// <exception cref="InvalidOperationException">
    /// No valid command has that verb — the name is not a verb of the machine, or the work order's status or
    /// <paramref name="currentUser"/>'s role rules it out. The three verbs named "Cancel" never compete: their
    /// guards (Assigned, In Progress, In Progress while waiting on a vendor) are mutually exclusive, so a match
    /// is always unique.
    /// </exception>
    public IStateCommand GetMatchingCommand(WorkOrder order, Employee currentUser, string name)
    {
        var stateCommand = GetValidStateCommands(order, currentUser)
        .Single(command => command.Matches(name));
        return stateCommand;
    }
}
