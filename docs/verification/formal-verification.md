# Formal Verification: Work-Order Lifecycle

## What is modelled

A TLA+ model of the work-order status lifecycle, mirroring the C# state commands in
`src/Core/Model/StateCommands`. The model captures:

- **Statuses**: `Draft`, `Assigned`, `InProgress`, `Complete`, `Cancelled`
- **Assignee**: `none` (NoOne) or one of the employees `creator`, `worker`, `bot`
- **waitingOnVendor**: boolean flag (the InProgress sub-state `WorkOrder.WaitingOnVendorSince != null`)
- **history**: a bounded sequence of `<<from, to>>` status pairs recording every transition

Each TLA+ action corresponds to one C# state command, guarded exactly as the C# begin status
and role/assignee rules say:

| C# Command | From | To | Guard |
|---|---|---|---|
| `SaveDraftCommand` | Draft | Draft | creator (assignee none) |
| `DraftToAssignedCommand` | Draft | Assigned | creator assigns to an employee |
| `AssignedToInProgressCommand` | Assigned | InProgress | assignee |
| `AssignedToCancelledCommand` | Assigned | Cancelled | creator |
| `InProgressToAssignedCommand` | InProgress | Assigned | assignee |
| `InProgressToCompleteCommand` | InProgress | Complete | assignee |
| `InProgressToCancelledCommand` | InProgress | Cancelled | creator, not waiting on vendor |
| `InProgressToWaitingOnVendorCommand` | InProgress | InProgress | assignee, not waiting on vendor |
| `WaitingOnVendorToInProgressCommand` | InProgress | InProgress | assignee, waiting on vendor |
| `WaitingOnVendorToCancelledCommand` | InProgress | Cancelled | creator, waiting on vendor |

The history sequence is bounded by the constant `MaxSteps` (set to 8 in the configs); every
action carries the guard `Len(history) < MaxSteps` to keep the state space finite.

## Invariants and properties

The main config (`WorkOrderLifecycle.cfg`) checks:

1. **TypeOK** (INVARIANT): `status` is a valid status, `assignee` is a valid employee or NoOne,
   `waitingOnVendor` is a boolean, `history` is a sequence of status pairs of length <= MaxSteps.
2. **AssignedHasAssignee** (INVARIANT): a work order in `Assigned` or `InProgress` always has a
   real assignee (not NoOne).
3. **HistoryConsistent** (INVARIANT): `history` is empty, or its first pair starts at `Draft`,
   each pair's `from` equals the previous pair's `to`, and the last pair's `to` equals `status`.
4. **TerminalIsFinal** (PROPERTY): once `status` is `Complete` or `Cancelled`, it never changes:
   `[](status \in Terminal => status' = status)`.

Liveness of reaching a terminal state is **not** asserted as a property of `Spec`, because
`SaveDraft` can loop and the `MaxSteps` bound can halt progress before a terminal state is
reached. Instead, reachability of each terminal status is proven by a dedicated config that
asserts the *negation* and expects TLC to report it violated (see below).

## How to run TLC

From the spec directory:

```bash
cd docs/verification/formal
# Main invariants (expected: "No error has been found.")
java -cp tla2tools.jar tlc2.TLC -deadlock -workers 4 WorkOrderLifecycle
# Reachability probes (expected: both invariants VIOLATED)
java -cp tla2tools.jar tlc2.TLC -deadlock -workers 4 -config WorkOrderLifecycleReach.cfg WorkOrderLifecycle
```

## TLC run result (main config)

TLC version: 2026.12.03.155548 (rev: 9184999)

```
Model checking completed. No error has been found.
519 states generated, 401 distinct states found, 0 states left on queue.
The depth of the complete state graph search is 9.
```

- **Distinct states found**: 401
- **Depth**: 9
- **Result**: No error has been found (TypeOK, AssignedHasAssignee, HistoryConsistent,
  TerminalIsFinal all hold; no deadlock).

## Reachability result (WorkOrderLifecycleReach.cfg)

`WorkOrderLifecycleReach.cfg` asserts `NeverComplete == status /= "Complete"` and
`NeverCancelled == status /= "Cancelled"`. TLC reports **both invariants violated**; each
counterexample is a proof that the corresponding terminal status is reachable:

- **NeverComplete violated** — counterexample of **5 states**
  (`Draft -> Draft -> Assigned -> InProgress -> Complete`).
- **NeverCancelled violated** — counterexample of **4 states**
  (`Draft -> Draft -> Assigned -> Cancelled`).

## Conformance test

`src/UnitTests/Core/Model/StateCommands/LifecycleModelConformanceTests.cs` reflects over every
non-abstract `StateCommandBase` subclass in Core, reads `GetBeginStatus` and `GetEndStatus`
(via reflection), and asserts the set of `{command, from, to}` equals
`docs/verification/formal/transitions.json` exactly. A new state command without a
corresponding entry in transitions.json fails the test with a message instructing to update
the TLA+ spec.

## Bug found

None found. The TLA+ model is consistent with the C# state commands: the main config model
check reports no error, and the reachability probes confirm both terminal states are reachable.

## Where it runs
- **Pull requests:** `LifecycleModelConformanceTests` runs in the unit-test step and checks that the C# state commands match `transitions.json`, the transition table the spec models.
- **Nightly and on demand:** the `TLA+ model check` job in **Verification (extended)** (`.github/workflows/verification-extended.yml`) runs TLC on both configs. The main config must pass; the reach config must be violated. The job also runs on any pull request that changes `docs/verification/formal/**`, but it is not a required check.
