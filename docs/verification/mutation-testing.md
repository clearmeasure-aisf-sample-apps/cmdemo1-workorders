# Mutation Testing (Stryker.NET)

## What mutation testing verifies

Stryker.NET applies random one-character mutations to the selected source files, re-runs the unit
tests, and records which mutations the tests detect. A test suite that kills most mutants proves the
tests are not hollow: they actually exercise the behaviour of the code, not just that it compiles and
returns some value. A high mutation score means a change to the model would be caught; a low score
means the tests leave behaviour untested.

## Scope

`stryker-config.json` (in `src/`) mutates `src/Core/Model` with the `mutate` glob
`Model/**/*.cs`, excluding:

- `Model/Messages/**` (bus message records — data carriers, no behaviour)
- `Model/Constants/**` (constant holders — no behaviour)

Actual files/folders under `src/Core/Model`:

- `Constants/`
- `DatedWorkOrderBatch.cs`
- `DueDateUrgency.cs`
- `Employee.cs`
- `EntityBase.cs`
- `Events/`
- `FieldRules/`
- `Messages/`
- `Role.cs`
- `SavedSearchView.cs`
- `StateCommands/`
- `Team.cs`
- `Vendor.cs`
- `WorkOrder.cs`
- `WorkOrderAttachment.cs`
- `WorkOrderFieldRules.cs`
- `WorkOrderPriority.cs`
- `WorkOrderStatus.cs`
- `WorkOrderStatusChange.cs`
- `WorkOrderStatusJsonConverter.cs`

(No `WeatherForecast.cs` exists in this folder, so that exclusion is omitted.)

Tests run: the existing NUnit project `src/UnitTests/UnitTests.csproj`, Release configuration,
per-test coverage analysis.

## How to run

- `./scripts/mutation/run-mutation.sh` (bash)
- `pwsh scripts/mutation/run-mutation.ps1` (PowerShell)

Both restore the local dotnet tool (`.config/dotnet-tools.json`, `dotnet-stryker 4.16.0`) and run:

```
dotnet stryker --config-file stryker-config.json --output ../TestResults
```

The scripts print the path of the generated `mutation-report.html`.

## Report location

`TestResults/<timestamp>/reports/mutation-report.html` (plus `.json` and cleartext reports).
`TestResults/` is git-ignored and is a generated root entry the repo-root allowlist gate ignores.

## Thresholds

Current configuration is report-only: `break: 0` (Stryker never fails on mutation score, only on
internal errors), with `high: 90` / `low: 80` bands for reading the report. Plan: once the first
measured score is known and the suite is tightened, raise `break` to `80` to gate on score.

## Results

Config: Stryker.NET 4.16.0 (local tool, `.config/dotnet-tools.json`), `src/stryker-config.json`
mutates `src/Core/Model` (excluding `Messages` and `Constants`), runs only the Core unit tests
(test-case-filter `FullyQualifiedName~ClearMeasure.Bootcamp.UnitTests.Core`) with concurrency 2; a
full run takes about 3 minutes on an 8-core Linux box. Break threshold 0 (report-only).

Baseline run (master): score 79.52% — Killed 232, Survived 20, NoCoverage 40, Timeout 1,
CompileError 24, Ignored 47.

After this branch's new tests: score 85.32% — Killed 249, Survived 9, NoCoverage 34.

Tests added to kill survivors: exact-limit boundary tests (`CreateDatedWorkOrdersCommand` batch
size, `SavedSearchView` query length), exact exception-message and default-value tests
(`AddAttachmentMetadataCommand`, `Team`, `WorkOrderAttachment`, `EntityBase.ToString`,
`WorkOrderStatus` lookup message), `DraftToAssignedCommand` bot-assignment event tests (bot,
non-bot, no roles), `WorkOrder.CanReassign` and `IsOverdue` true/false tests.

Remaining 9 survivors, by kind: equivalent mutants (removing `base.Execute` in `SaveDraftCommand`,
`InProgressToWaitingOnVendorCommand`, `WaitingOnVendorToInProgressCommand` leaves status unchanged
by design; empty-constructor block removal in `Employee`, `Team`, `Vendor`, `WorkOrderStatus`) and
two real gaps left as follow-ups: `SaveDraftCommand.TransitionVerbPastTense` text and the
`WorkOrder` description limit boundary (`<=` vs `<`) at `WorkOrder.cs:148`.

No production bug was found; the technique exposed weak tests.

Next step: raise `thresholds.break` to 80 once the follow-ups land.

## Where it runs
Nightly and on demand, in the `Mutation testing (Stryker.NET, Core model)` job of **Verification (extended)** (`.github/workflows/verification-extended.yml`). It also runs on pull requests that change that workflow. It is never a required pull-request check, and the HTML report is uploaded as the `mutation-report` artifact.
