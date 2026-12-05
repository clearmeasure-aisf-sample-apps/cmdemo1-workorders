using ClearMeasure.Bootcamp.Core.Model;
using ClearMeasure.Bootcamp.Core.Services;
using ClearMeasure.Bootcamp.Core.Services.Impl;
using FsCheck;
using FsCheck.Fluent;
using Shouldly;

namespace ClearMeasure.Bootcamp.UnitTests.Core.Model.PropertyBased;

/// <summary>
/// Property-based tests (FsCheck) for the WorkOrder state machine. They run random sequences of state
/// commands against a freshly created draft order and assert the invariants the domain documents in
/// <c>docs/domain/work-order-lifecycle.md</c>: only documented status edges are taken, terminal states have
/// no commands, identity (number/creator) is immutable, invalid commands are rejected without side effects,
/// offered commands match the current status, and dates stay consistent. Each FsCheck property runs
/// <see cref="NumberOfTests"/> cases and throws on the first failure.
/// </summary>
[TestFixture]
public class WorkOrderStateMachinePropertyTests
{
    private const int NumberOfTests = 300;

    /// <summary>The fixed "now" every command context uses, so the tests never depend on the system clock.</summary>
    private static readonly DateTime FixedNow = new(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);

    /// <summary>FsCheck config that runs <see cref="NumberOfTests"/> cases and throws on the first failure.</summary>
    private static readonly Config Config = Config.QuickThrowOnFailure.WithMaxTest(NumberOfTests);

    private static readonly StateCommandList CommandList = new();

    /// <summary>
    /// The status pairs a run of valid commands may produce, derived from the lifecycle doc:
    /// Draft→{Draft,Assigned}, Assigned→{InProgress,Cancelled}, InProgress→{InProgress,Assigned,Complete,Cancelled},
    /// and Complete/Cancelled have no outgoing edges.
    /// </summary>
    private static readonly HashSet<(WorkOrderStatus From, WorkOrderStatus To)> AllowedEdges =
    [
        (WorkOrderStatus.Draft, WorkOrderStatus.Draft),
        (WorkOrderStatus.Draft, WorkOrderStatus.Assigned),
        (WorkOrderStatus.Assigned, WorkOrderStatus.InProgress),
        (WorkOrderStatus.Assigned, WorkOrderStatus.Cancelled),
        (WorkOrderStatus.InProgress, WorkOrderStatus.InProgress),
        (WorkOrderStatus.InProgress, WorkOrderStatus.Assigned),
        (WorkOrderStatus.InProgress, WorkOrderStatus.Complete),
        (WorkOrderStatus.InProgress, WorkOrderStatus.Cancelled)
    ];

    /// <summary>The context handed to every executed command, with a fixed UTC date so tests are deterministic.</summary>
    private static StateCommandContext Context() => new() { CurrentDateTime = FixedNow };

    /// <summary>Runs one FsCheck property, throwing on the first failing case.</summary>
    private static void Run(Property property) => Check.One(Config, property);

    /// <summary>Runs one step: executes the command when it is valid, otherwise leaves the order untouched.</summary>
    private static void ApplyStep(WorkOrder order, WorkOrderStepGenerators.TestActors actors, WorkOrderStepGenerators.CommandStep step)
    {
        var command = step.Materialize(order, actors.ByIndex(step.ActorIndex));
        if (command.IsValid())
        {
            command.Execute(Context());
        }
    }

    /// <summary>True when every status change in the run is unchanged or a documented lifecycle edge.</summary>
    private static bool EveryChangeIsADocumentedEdge(WorkOrder order, WorkOrderStepGenerators.TestActors actors, List<WorkOrderStepGenerators.CommandStep> steps)
    {
        foreach (var step in steps)
        {
            var before = order.Status;
            ApplyStep(order, actors, step);
            var after = order.Status;
            if (before != after && !AllowedEdges.Contains((before, after)))
            {
                return false;
            }
        }
        return true;
    }

    /// <summary>True when running the steps leaves the work-order number and creator unchanged.</summary>
    private static bool NumberAndCreatorSurvive(WorkOrder order, WorkOrderStepGenerators.TestActors actors, List<WorkOrderStepGenerators.CommandStep> steps)
    {
        var originalNumber = order.Number;
        var originalCreator = order.Creator;
        foreach (var step in steps)
        {
            ApplyStep(order, actors, step);
        }
        return order.Number == originalNumber && order.Creator == originalCreator;
    }

    /// <summary>
    /// True when an invalid command throws <see cref="InvalidOperationException"/> and leaves status, dates,
    /// assignee and the waiting-on-vendor timestamp untouched.
    /// </summary>
    private static bool InvalidCommandChangesNothing(WorkOrder order, WorkOrderStepGenerators.CommandStep step)
    {
        var actors = WorkOrderStepGenerators.TestActors.Create();
        var command = step.Materialize(order, actors.ByIndex(step.ActorIndex));
        if (command.IsValid())
        {
            // Valid steps are covered by the other properties; only the invalid ones matter here.
            return true;
        }

        var statusBefore = order.Status;
        var assignedDateBefore = order.AssignedDate;
        var completedDateBefore = order.CompletedDate;
        var createdDateBefore = order.CreatedDate;
        var assigneeBefore = order.Assignee;
        var waitingBefore = order.WaitingOnVendorSince;

        Should.Throw<InvalidOperationException>(() => command.Execute(Context()));

        return order.Status == statusBefore
            && order.AssignedDate == assignedDateBefore
            && order.CompletedDate == completedDateBefore
            && order.CreatedDate == createdDateBefore
            && order.Assignee == assigneeBefore
            && order.WaitingOnVendorSince == waitingBefore;
    }

    /// <summary>True when the run ends Complete with a completed date, or Cancelled with no assignee/assigned date.</summary>
    private static bool DatesStayConsistent(WorkOrder order)
    {
        if (order.Status == WorkOrderStatus.Complete && order.CompletedDate is null)
        {
            return false;
        }
        if (order.Status == WorkOrderStatus.Cancelled && (order.Assignee is not null || order.AssignedDate is not null))
        {
            return false;
        }
        return true;
    }

    /// <summary>Runs the steps against a fresh draft order and reports whether every date invariant holds.</summary>
    private static bool DatesConsistentAfterSteps(WorkOrderStepGenerators.TestActors actors, List<WorkOrderStepGenerators.CommandStep> steps)
    {
        var order = WorkOrderStepGenerators.CreateDraftOrder(actors);
        foreach (var step in steps)
        {
            ApplyStep(order, actors, step);
        }
        return DatesStayConsistent(order);
    }

    /// <summary>True when every terminal status offers no valid command to any of the three actors.</summary>
    private static bool TerminalStatusesOfferNoCommands(WorkOrderStepGenerators.TestActors actors)
    {
        foreach (var terminal in new[] { WorkOrderStatus.Complete, WorkOrderStatus.Cancelled })
        {
            var order = WorkOrderStepGenerators.CreateDraftOrder(actors);
            order.Status = terminal;
            foreach (var actor in new[] { actors.Creator, actors.Assignee, actors.Stranger })
            {
                if (CommandList.GetValidStateCommands(order, actor).Length != 0)
                {
                    return false;
                }
            }
        }
        return true;
    }

    /// <summary>True when, for every status and actor, each offered command starts from that status.</summary>
    private static bool AllStatusesOfferMatchingBeginStatus(WorkOrderStepGenerators.TestActors actors) =>
        WorkOrderStatus.GetAllItems().All(status => AllActorsOfferMatchingCommands(status, actors));

    /// <summary>True when every actor's offered commands for <paramref name="status"/> start from that status.</summary>
    private static bool AllActorsOfferMatchingCommands(WorkOrderStatus status, WorkOrderStepGenerators.TestActors actors)
    {
        var actorsArray = new[] { actors.Creator, actors.Assignee, actors.Stranger };
        var order = WorkOrderStepGenerators.CreateDraftOrder(actors);
        order.Status = status;
        return actorsArray.All(actor =>
            CommandList.GetValidStateCommands(order, actor).All(command => command.GetBeginStatus() == status));
    }

    [FsCheck.NUnit.Property(MaxTest = 1)]
    public bool Should_OnlyMoveAlongDocumentedEdges()
    {
        var property = Prop.ForAll(WorkOrderStepGenerators.StepArbitrary(), steps =>
        {
            var actors = WorkOrderStepGenerators.TestActors.Create();
            return EveryChangeIsADocumentedEdge(WorkOrderStepGenerators.CreateDraftOrder(actors), actors, steps);
        });
        Run(property);
        return true;
    }

    [Test]
    public void Should_HaveNoValidCommands_WhenTerminal()
    {
        TerminalStatusesOfferNoCommands(WorkOrderStepGenerators.TestActors.Create()).ShouldBeTrue();
    }

    [FsCheck.NUnit.Property(MaxTest = 1)]
    public bool Should_NeverChangeNumberOrCreator()
    {
        var property = Prop.ForAll(WorkOrderStepGenerators.StepArbitrary(), steps =>
        {
            var actors = WorkOrderStepGenerators.TestActors.Create();
            return NumberAndCreatorSurvive(WorkOrderStepGenerators.CreateDraftOrder(actors), actors, steps);
        });
        Run(property);
        return true;
    }

    [FsCheck.NUnit.Property(MaxTest = 1)]
    public bool Should_RejectInvalidCommandAndChangeNothing()
    {
        var property = Prop.ForAll(WorkOrderStepGenerators.SingleStepArbitrary(), step =>
            InvalidCommandChangesNothing(WorkOrderStepGenerators.CreateDraftOrder(WorkOrderStepGenerators.TestActors.Create()), step));
        Run(property);
        return true;
    }

    [Test]
    public void Should_OnlyOfferCommandsMatchingCurrentStatus()
    {
        AllStatusesOfferMatchingBeginStatus(WorkOrderStepGenerators.TestActors.Create()).ShouldBeTrue();
    }

    [FsCheck.NUnit.Property(MaxTest = 1)]
    public bool Should_KeepDatesConsistent()
    {
        var property = Prop.ForAll(WorkOrderStepGenerators.StepArbitrary(), steps =>
        {
            var actors = WorkOrderStepGenerators.TestActors.Create();
            return DatesConsistentAfterSteps(actors, steps);
        });
        Run(property);
        return true;
    }
}
