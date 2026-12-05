------------------------------ MODULE WorkOrderLifecycle ------------------------------

(* Model of the work-order status lifecycle, mirroring the C# state commands in
   src/Core/Model/StateCommands. Each action is guarded exactly as the C# begin
   status and role/assignee rules say. WaitingOnVendor is the InProgress sub-state
   WorkOrder.WaitingOnVendorSince /= null. *)

EXTENDS Naturals, Sequences, FiniteSets

CONSTANT MaxSteps

ASSUME MaxSteps >= 1

Statuses  == {"Draft", "Assigned", "InProgress", "Complete", "Cancelled"}
Terminal  == {"Complete", "Cancelled"}
Employees == {"creator", "worker", "bot"}
NoOne     == "none"

VARIABLES status, assignee, waitingOnVendor, history

vars == <<status, assignee, waitingOnVendor, history>>

Init ==
  /\ status               = "Draft"
  /\ assignee             = NoOne
  /\ waitingOnVendor      = FALSE
  /\ history              = << >>

AppendHistory(from, to) ==
  history' = Append(history, <<from, to>>)

SaveDraft ==
  /\ status = "Draft"
  /\ assignee = NoOne
  /\ waitingOnVendor = FALSE
  /\ status' = "Draft"
  /\ assignee' = NoOne
  /\ waitingOnVendor' = FALSE
  /\ AppendHistory("Draft", "Draft")
  /\ Len(history) < MaxSteps

DraftToAssigned ==
  /\ status = "Draft"
  /\ assignee = NoOne
  /\ waitingOnVendor = FALSE
  /\ status' = "Assigned"
  /\ assignee' \in Employees \ {NoOne}
  /\ waitingOnVendor' = FALSE
  /\ AppendHistory("Draft", "Assigned")
  /\ Len(history) < MaxSteps

AssignedToInProgress ==
  /\ status = "Assigned"
  /\ assignee \in Employees \ {NoOne}
  /\ waitingOnVendor = FALSE
  /\ status' = "InProgress"
  /\ assignee' = assignee
  /\ waitingOnVendor' = FALSE
  /\ AppendHistory("Assigned", "InProgress")
  /\ Len(history) < MaxSteps

AssignedToCancelled ==
  /\ status = "Assigned"
  /\ assignee \in Employees \ {NoOne}
  /\ waitingOnVendor = FALSE
  /\ status' = "Cancelled"
  /\ assignee' = NoOne
  /\ waitingOnVendor' = FALSE
  /\ AppendHistory("Assigned", "Cancelled")
  /\ Len(history) < MaxSteps

InProgressToAssigned ==
  /\ status = "InProgress"
  /\ assignee \in Employees \ {NoOne}
  /\ waitingOnVendor = FALSE
  /\ status' = "Assigned"
  /\ assignee' = assignee
  /\ waitingOnVendor' = FALSE
  /\ AppendHistory("InProgress", "Assigned")
  /\ Len(history) < MaxSteps

InProgressToComplete ==
  /\ status = "InProgress"
  /\ assignee \in Employees \ {NoOne}
  /\ waitingOnVendor = FALSE
  /\ status' = "Complete"
  /\ assignee' = assignee
  /\ waitingOnVendor' = FALSE
  /\ AppendHistory("InProgress", "Complete")
  /\ Len(history) < MaxSteps

InProgressToCancelled ==
  /\ status = "InProgress"
  /\ assignee \in Employees \ {NoOne}
  /\ waitingOnVendor = FALSE
  /\ status' = "Cancelled"
  /\ assignee' = NoOne
  /\ waitingOnVendor' = FALSE
  /\ AppendHistory("InProgress", "Cancelled")
  /\ Len(history) < MaxSteps

InProgressToWaitingOnVendor ==
  /\ status = "InProgress"
  /\ assignee \in Employees \ {NoOne}
  /\ waitingOnVendor = FALSE
  /\ status' = "InProgress"
  /\ assignee' = assignee
  /\ waitingOnVendor' = TRUE
  /\ AppendHistory("InProgress", "InProgress")
  /\ Len(history) < MaxSteps

WaitingOnVendorToInProgress ==
  /\ status = "InProgress"
  /\ assignee \in Employees \ {NoOne}
  /\ waitingOnVendor = TRUE
  /\ status' = "InProgress"
  /\ assignee' = assignee
  /\ waitingOnVendor' = FALSE
  /\ AppendHistory("InProgress", "InProgress")
  /\ Len(history) < MaxSteps

WaitingOnVendorToCancelled ==
  /\ status = "InProgress"
  /\ assignee \in Employees \ {NoOne}
  /\ waitingOnVendor = TRUE
  /\ status' = "Cancelled"
  /\ assignee' = NoOne
  /\ waitingOnVendor' = FALSE
  /\ AppendHistory("InProgress", "Cancelled")
  /\ Len(history) < MaxSteps

Next ==
  SaveDraft
  \/ DraftToAssigned
  \/ AssignedToInProgress
  \/ AssignedToCancelled
  \/ InProgressToAssigned
  \/ InProgressToComplete
  \/ InProgressToCancelled
  \/ InProgressToWaitingOnVendor
  \/ WaitingOnVendorToInProgress
  \/ WaitingOnVendorToCancelled

Spec == Init /\ [][Next]_vars /\ WF_vars(Next)

TypeOK ==
  /\ status \in Statuses
  /\ assignee \in Employees \cup {NoOne}
  /\ waitingOnVendor \in BOOLEAN
  /\ history \in Seq(Statuses \X Statuses)
  /\ Len(history) <= MaxSteps

AssignedHasAssignee ==
  status \in {"Assigned", "InProgress"} =>
    (assignee \in Employees \ {NoOne})
    /\ (assignee /= NoOne)

TerminalUnchanged ==
  status \in Terminal => status' = status

TerminalIsFinal ==
  [][TerminalUnchanged]_vars

HistoryConsistent ==
  Len(history) = 0
  \/ ((\A i \in 2..Len(history): history[i][1] = history[i-1][2])
      /\ history[Len(history)][2] = status
      /\ history[1][1] = "Draft")

(* Reachability probes: WorkOrderLifecycleReach.cfg expects TLC to report these
   VIOLATED; a counterexample proves the corresponding status is reachable. *)
NeverComplete == status /= "Complete"
NeverCancelled == status /= "Cancelled"

=============================================================================
