# Verification technique: auditing the work-order status history

## What the audit trail guarantees

Every time a work order's status changes, `StateCommandHandler` persists one `WorkOrderStatusChange` row in the same
database transaction as the work order itself (via `WorkOrderStatusTransition`). Dated work orders, which are created
already in the `Assigned` status, get a `None → Assigned` row when the batch is persisted
(`DatedWorkOrderBatchCreator.CreationChange`). The trail therefore guarantees, for every work order:

1. **Chain**: each entry's `FromStatus` equals the previous entry's `ToStatus` (ordered by `ChangedDate`).
2. **Start**: the first entry starts from `None` or `Draft`.
3. **End**: the last entry's `ToStatus` equals the work order's current status.
4. **Real change**: no entry has `FromStatus == ToStatus`.
5. **Actor**: no entry has an empty `ChangedById`.

## The invariants `StatusHistoryAudit.FindGaps` checks

`src/Core/Model/StatusHistoryAudit.cs` — `FindGaps(WorkOrderStatus currentStatus, IEnumerable<WorkOrderStatusChange> history)`
orders the history by `ChangedDate` and returns one human-readable string per violated invariant (the five above, plus
the per-entry checks 4 and 5 applied to every row). An empty result proves the persisted history of that work order is
complete and consistent.

## How to run it

- **MCP tool** (the production entry point, registered in `McpServerApplication` and `ServerServices`):
  `audit-work-order-history` with the work order number. It loads the order and its history through the bus
  (`WorkOrderByNumberQuery`, `WorkOrderStatusHistoryQuery`) and reports the gaps, or
  “The status history of {number} is complete and consistent: no gaps found.”
- **Unit tests**: `dotnet test src/UnitTests -c Release --filter "FullyQualifiedName~StatusHistoryAuditTests"`.
- **Integration tests**: `dotnet test src/IntegrationTests -c Release --filter "FullyQualifiedName~StatusHistoryAudit"`
  (drives a full lifecycle through the real `StateCommandHandler` on a real database, reloads the history through
  `WorkOrderStatusHistoryQueryHandler`, and asserts `FindGaps` is empty; also proves dated work orders get their
  `None → Assigned` row).

## Paths checked (status changes without `StateCommandHandler`?)

Every place that assigns `WorkOrder.Status` or persists a work order in a changed status:

| Path | Status change? | History row? |
|---|---|---|
| `StateCommandHandler` (all state commands: assign, begin, shelve, complete, cancel, waiting-on-vendor) | yes | yes — `WorkOrderStatusTransition` in the same transaction |
| `src/DataAccess/Handlers/DatedWorkOrderBatchCreator.cs` (dated work orders, created directly as `Assigned`) | creation in `Assigned` | **was missing — fixed**: `None → Assigned` row per created order, same transaction |
| `src/UI/Api/WorkOrderBulkImportProcessor.cs` (bulk import) | no — creates drafts, then sends `SaveDraftCommand` through the bus | not needed (no status move); draft edits go through the handler |
| `src/Core/Services/Impl/WorkOrderBuilder.cs` | no — builds new drafts in memory; persisted via `SaveDraftCommand` | not needed |
| `src/McpServer/Tools/Arguments/NewWorkOrderArguments.cs` (MCP `create-work-order`) | no — builds a draft, saved via `SaveDraftCommand` | not needed |
| `src/McpServer/Tools/WorkOrderTools.cs` (`execute-work-order-command`) | yes, via state commands through the bus | yes (handler) |
| `src/McpServer/Tools/DatedWorkOrderScheduling.cs` (MCP dated scheduling) | via `CreateDatedWorkOrdersCommand` | yes (fixed batch creator) |
| `src/Worker/Sagas/AiBotWorkerOrder/AiBotWorkOrderSaga.cs` (AI bot worker) | yes, via `AssignedToInProgressCommand` / `InProgressToCompleteCommand` through the bus | yes (handler) |
| `src/LlmGateway` (application chat) | reads statuses; sends state commands through the bus | yes (handler) |
| `src/UI` (Blazor pages, `WorkOrderManage`) | only through state commands via the bus | yes (handler) |

Waiting-on-vendor / resume are sub-states of `InProgress` (only `WaitingOnVendorSince` changes) and intentionally
write no history row — `FindGaps` is unaffected because the status does not move.

## Bug found

**Yes.** Dated work orders (`CreateDatedWorkOrdersCommand` → `DatedWorkOrderBatchCreator`) were persisted directly in
the `Assigned` status with **no history row**, so their audit chain started at `Assigned` — violating invariant 2
(first entry must start from `None` or `Draft`). Any later transition (e.g. `Assigned → InProgress`) produced a chain
whose first entry started from `Assigned`, which `FindGaps` reports as a gap. Fixed in
`DatedWorkOrderBatchCreator.SaveInOneTransactionAsync`: after the work orders are saved (so their Ids exist), one
`None → Assigned` `WorkOrderStatusChange` row is written per order through `WorkOrderStatusTransition`, in the same
transaction. Proven by `DatedWorkOrderCreationHistoryTests.CreateAsync_WritesNoneToAssignedHistoryRow_ForEveryCreatedOrder`.

## Evidence for “none found” elsewhere

No other production code path mutates `WorkOrder.Status` outside a state command: a repository-wide search for
`Status =` assignments on work orders and for `SaveChanges` call sites in `Core`, `DataAccess`, `UI/Server`, `UI/Api`,
`McpServer`, `Worker` and `LlmGateway` found only the paths in the table above; all mutation paths funnel through
`StateCommandHandler` (in-process bus or remoted bus), which records the row in the same transaction.
