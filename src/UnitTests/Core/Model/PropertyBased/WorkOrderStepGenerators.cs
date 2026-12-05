using ClearMeasure.Bootcamp.Core.Model;
using ClearMeasure.Bootcamp.Core.Model.StateCommands;
using ClearMeasure.Bootcamp.Core.Services;
using ClearMeasure.Bootcamp.UnitTests.TestSupport;
using FsCheck;
using FsCheck.Fluent;

namespace ClearMeasure.Bootcamp.UnitTests.Core.Model.PropertyBased;

/// <summary>
/// FsCheck value types and helpers for the WorkOrder state-machine property tests. All the types live
/// nested inside this single public class so the file keeps one public top-level type (the
/// multiple-public-types ratchet). A <see cref="CommandStep"/> is one state command, run by one of the three
/// actors in <see cref="TestActors"/>; <see cref="CommandKind"/> mirrors the closed set in
/// <see cref="ClearMeasure.Bootcamp.Core.Services.Impl.StateCommandList.GetAllStateCommands"/>.
/// </summary>
public static class WorkOrderStepGenerators
{
    /// <summary>
    /// The three actors a property test drives the state machine with, each with a distinct non-empty
    /// <see cref="Employee.Id"/>. The creator created the order; the assignee is who it is assigned to; the
    /// stranger is neither, used to prove role checks reject an unauthorized user.
    /// </summary>
    public sealed record TestActors(Employee Creator, Employee Assignee, Employee Stranger)
    {
        /// <summary>Builds the three actors with distinct, non-empty Guid identifiers.</summary>
        public static TestActors Create() => new(
            EmployeeBuilder.Create("creator").WithId(Guid.NewGuid()).Build(),
            EmployeeBuilder.Create("assignee").WithId(Guid.NewGuid()).Build(),
            EmployeeBuilder.Create("stranger").WithId(Guid.NewGuid()).Build());

        /// <summary>Returns the actor selected by <paramref name="index"/> modulo three (0 creator, 1 assignee, 2 stranger).</summary>
        public Employee ByIndex(int index)
        {
            var normalized = ((index % 3) + 3) % 3;
            return normalized switch
            {
                0 => Creator,
                1 => Assignee,
                _ => Stranger
            };
        }
    }

    /// <summary>
    /// A single step in a randomly generated state-machine run: one of the state commands picked to run by
    /// one of the three actors. FsCheck auto-derives a generator for this record (enum kind plus int actor).
    /// </summary>
    public sealed record CommandStep(CommandKind Kind, int ActorIndex)
    {
        /// <summary>Builds the concrete state command this step represents, run by <paramref name="actor"/> on <paramref name="order"/>.</summary>
        public IStateCommand Materialize(WorkOrder order, Employee actor) => Kind switch
        {
            CommandKind.Save => new SaveDraftCommand(order, actor),
            CommandKind.Assign => new DraftToAssignedCommand(order, actor),
            CommandKind.Begin => new AssignedToInProgressCommand(order, actor),
            CommandKind.WaitOnVendor => new InProgressToWaitingOnVendorCommand(order, actor),
            CommandKind.Resume => new WaitingOnVendorToInProgressCommand(order, actor),
            CommandKind.Shelve => new InProgressToAssignedCommand(order, actor),
            CommandKind.Complete => new InProgressToCompleteCommand(order, actor),
            CommandKind.CancelFromInProgress => new InProgressToCancelledCommand(order, actor),
            CommandKind.CancelFromWaitingOnVendor => new WaitingOnVendorToCancelledCommand(order, actor),
            CommandKind.CancelFromAssigned => new AssignedToCancelledCommand(order, actor),
            _ => throw new ArgumentOutOfRangeException(nameof(Kind))
        };
    }

    /// <summary>
    /// The closed set of state commands, mirroring <c>StateCommandList.GetAllStateCommands</c>. FsCheck
    /// auto-generates every value, which is exactly the command vocabulary the state machine offers.
    /// </summary>
    public enum CommandKind
    {
        /// <summary>Save a draft (creator, Draft).</summary>
        Save,
        /// <summary>Assign a draft to the assignee (creator, Draft).</summary>
        Assign,
        /// <summary>Begin assigned work (assignee, Assigned).</summary>
        Begin,
        /// <summary>Mark in-progress work as waiting on a vendor (assignee, InProgress).</summary>
        WaitOnVendor,
        /// <summary>Resume work that was waiting on a vendor (assignee, InProgress).</summary>
        Resume,
        /// <summary>Shelve in-progress work back to Assigned (assignee, InProgress).</summary>
        Shelve,
        /// <summary>Complete in-progress work (assignee, InProgress).</summary>
        Complete,
        /// <summary>Cancel in-progress work (creator, InProgress, not waiting on a vendor).</summary>
        CancelFromInProgress,
        /// <summary>Cancel in-progress work that is waiting on a vendor (creator, InProgress, waiting).</summary>
        CancelFromWaitingOnVendor,
        /// <summary>Cancel assigned work (creator, Assigned).</summary>
        CancelFromAssigned
    }

    /// <summary>Generates a single step: a random command kind run by a random actor index (0..2).</summary>
    public static Gen<CommandStep> SingleStepGenerator() =>
        from kind in Gen.Elements(Enum.GetValues<CommandKind>())
        from actorIndex in Gen.Choose(0, 3)
        select new CommandStep(kind, actorIndex);

    /// <summary>FsCheck arbitrary for a single step.</summary>
    public static Arbitrary<CommandStep> SingleStepArbitrary() => SingleStepGenerator().ToArbitrary();

    /// <summary>
    /// FsCheck arbitrary for a random sequence of 0..40 steps, so a whole run of the state machine is
    /// generated in one case.
    /// </summary>
    public static Arbitrary<List<CommandStep>> StepArbitrary() =>
        SingleStepGenerator().ListOf(41).ToArbitrary();

    /// <summary>
    /// Builds a fresh draft work order created by the creator and assigned to the assignee, so the property
    /// tests start from the documented initial state.
    /// </summary>
    public static WorkOrder CreateDraftOrder(TestActors actors) =>
        WorkOrderBuilder.Create()
            .WithNumber("WO-1")
            .CreatedBy(actors.Creator)
            .AssignedTo(actors.Assignee)
            .WithStatus(WorkOrderStatus.Draft)
            .Build();
}
