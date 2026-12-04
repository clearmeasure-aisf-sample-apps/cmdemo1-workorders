# A/B Testing: `ab-assign-picker` (Work Order Assign Flow)

Working A/B experiment example on the work-order assign flow.

## Hypothesis

Presenting assignees ordered by current open workload (variant B) instead of the legacy flat
list (variant A) reduces the time from opening the assign picker to completing an assignment.

## Metric

`MsFromOpenToAssign` — milliseconds between `ExperimentExposure` (picker open) and
`ExperimentConversion` (Assign submitted), per work order.

- **Exposure event** (picker open, logged once per page load when the flag is on):
  `ExperimentExposure {Experiment} {Variant}`
- **Conversion event** (Assign command submitted while the experiment is on):
  `ExperimentConversion {Experiment} {Variant} {WorkOrderNumber} {MsFromOpenToAssign}`

Events are plain structured log entries (`Logger.LogInformation` in `WorkOrderManage`), so they
land in wherever the app already ships logs (Serilog → console/files; OpenTelemetry logs → App
Insights when `APPLICATIONINSIGHTS_CONNECTION_STRING` is set). No PII beyond the existing
username usage (usernames are the app's identity and are never part of these events).

## Variants

- **Variant A (control)** — today's picker, unchanged: every employee in query order, blank
  "unassigned" entry first, no markers.
- **Variant B (experiment)** — only employees who can fulfil
  (`Employee.CanFulfillWorkOrder()`), sorted by open workload ascending
  (`EmployeeWorkLoadSummaryQuery.AssignedAndOpen`), current user first, ties by display name, and
  a small " (suggested)" marker on the first option. When the `team-management` flag is off
  (workload data unavailable) it falls back to display name with the current user first.

Flag off → everyone gets A and no events are logged.

## Bucketing

`ExperimentAssignment.Variant(experimentKey, userName)` (`src/Core/Experiments/ExperimentAssignment.cs`):
SHA-256 of `key + ":" + userName`; first hash byte even → `A`, odd → `B`. Deterministic across
processes and restarts (never `string.GetHashCode`, which is randomized per process). Unit tests
cover stability and a 1000-user distribution (expected 45–55% per arm).

## Turning it on

**No Octopus Feature Flags entry exists yet, so every environment uses the code default: off.**
To enable:

- **Per user (UAT):** create the `ab-assign-picker` flag in Octopus Feature Flags, add the
  environment with the switch **on**, and one rule: **Context attribute** `username` **one of**
  the usernames to bucket (see "Targeting a user" in `docs/feature-flags.md`). `DemoEmployeeSeeder`
  already creates the `ab-assign-picker` flag user automatically.
- **Per environment:** set the Octopus switch on for the environment (all users), or set
  `FeatureFlags:ab-assign-picker` in `appsettings.json` / environment configuration for that host.

Evaluation order per flag: Octopus Feature Flags → `FeatureFlags` config section → code default
(`false`).

## Reading results (App Insights KQL)

Both events are logged with named properties `Experiment`, `Variant`, `WorkOrderNumber`
(conversion only) and `MsFromOpenToAssign` (conversion only). Example KQL over the two events:

```kql
let exposure = union AppLogs
| where tostring(message) startswith "ExperimentExposure"
| extend Variant = tostring(customDimensions.Variant)
| project ts = timestamp, Variant;
let conversion = union AppLogs
| where tostring(message) startswith "ExperimentConversion"
| project Variant = tostring(customDimensions.Variant),
           WorkOrderNumber = tostring(customDimensions.WorkOrderNumber),
           MsFromOpenToAssign = todouble(customDimensions.MsFromOpenToAssign);
conversion
| summarize AvgMs = avg(MsFromOpenToAssign), Assignments = count() by bin(Variant)
```

(For console/file logs without App Insights, grep for `ExperimentExposure` / `ExperimentConversion`
and group by the `Variant` field; compare mean/median `MsFromOpenToAssign` between A and B.)

## Bugs found

**Assign button enabled with no assignee (fixed).** The manage page rendered the primary
`Assign` command button for a draft work order even when no assignee was selected in the
picker (the picker's blank "unassigned" entry was a valid selection), and
`DraftToAssignedCommand` accepted the submission, producing a work order in `Assigned` status
with a **null assignee**. Reproduced against the original code:

```
Failed AssignButton_Should_BeDisabled_WhenNoAssigneeSelected [511 ms]
Error Message:
 Shouldly.ShouldAssertException : await component.WaitForElementAsync(AssignButtonSelector());

         button.HasAttribute("disabled")
 should be
True
 but was
False
```

Fix: `WorkOrderManage.IsCommandDisabled` disables the `DraftToAssignedCommand` button while
`Model.AssignedToUserName` is empty (applies to both variants; other command buttons are
unchanged). Test: `AssignButtonTests`.

**Finding (not fixed in variant A):** the legacy picker (variant A, and the flag-off behavior)
lists every employee, including employees who cannot fulfil, and the state machine accepts
assigning a draft to any of them. Variant B mitigates this by listing only fulfil-capable
employees. Changing variant A is out of scope for this experiment (variant A must stay
unchanged); a follow-up could enforce fulfil capability in `DraftToAssignedCommand`.

The server side accepts it too. A repro integration test run against unmodified `origin/master`
(`DraftToAssignedCommand` on a saved draft with `Assignee = null`, reloaded with `Include(x => x.Assignee)`)
fails, while the control test with an assignee passes:

```
DraftAssignedWithAssignee_ReloadsAssignee: Passed
DraftCannotBeAssignedWithoutAssignee: Failed
  reloaded.Status == WorkOrderStatus.Assigned && reloaded.Assignee is null
    should be False, but was True (assigned with no assignee)
```

This PR fixes the UI path (the button is disabled). `DraftToAssignedCommand.Execute` now throws
`InvalidOperationException` before the status change, so a direct handler/API call also cannot persist
Assigned with no assignee; covered by `DraftToAssignedCommandTests` and
`StateCommandHandlerForAssignTests`.
