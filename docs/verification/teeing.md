# Teeing (Scientist Pattern)

## What teeing is

Teeing (the "scientist" pattern) runs a **candidate** implementation of a read query *next to* the
production **control** implementation, always returns the **control** result to the caller, and
records any mismatch between the two. The candidate is a probe, never a source of truth: it can
never change, delay, or throw into the control path.

- **vs tap compare**: a tap compare intercepts a single call and diffs request/response payloads
  between two endpoints side by side (often at the HTTP/network layer). Teeing is in-process and
  query-level: both implementations run against the same live data inside the request pipeline, so
  the comparison is about *results for the same input*, not captured traffic.
- **vs shadowing**: shadowing routes a copy of real traffic to a new system and observes its output
  (sometimes letting the shadow answer a subset). Teeing is narrower: it is a read-query A/B inside
  the same service, same database, same request, with the control always winning.

## Target

`WorkOrderCountByStatusQuery` — the control handler
(`src/DataAccess/Handlers/WorkOrderCountByStatusQueryHandler.cs`) counts per status with a SQL
`GroupBy`. The candidate
(`src/DataAccess/Teeing/WorkOrderCountByStatusCandidate.cs`) deliberately uses a different shape:
it loads only the `Status` column and counts in memory, so a divergence would surface a bug in
either query form.

## How to switch it on

Disabled by default. Enable with configuration key `Teeing:StatusCounts:Enabled` (environment
variable `Teeing__StatusCounts__Enabled=true`):

```
Teeing__StatusCounts__Enabled=true
```

The setting lives in `src/UI/Server/appsettings.json` under the top-level `"Teeing"` section. When
disabled, the candidate is never invoked and the control result is returned directly.

## What is logged / metric

- **Log** (Warning): `TeeMismatch {Experiment} {Keys}` — only when at least one status key differs;
  `Experiment` is `status-counts` and `Keys` is the comma-joined, ordinal-sorted list of differing
  keys.
- **Log** (Warning, with exception): `TeeCandidateFailed {Experiment}` — when the candidate throws
  anything other than `OperationCanceledException`. The control result is still returned.
- **Metric**: counter `workorders.tee.mismatches` on meter `ClearMeasure.Bootcamp.Teeing`, tag
  `experiment=status-counts`. Incremented by the number of mismatched keys (only when > 0).

## Application Insights KQL

Find `TeeMismatch` log traces (warning-level log lines):

```kql
AppLog
| where message has "TeeMismatch"
| project timestamp, message
```

Or by the counter metric:

```kql
CustomMetrics
| where Name == "workorders.tee.mismatches"
| where Tags has "experiment"
```

## Cost caveat

Teeing **doubles the query work** for the instrumented request while enabled: the control runs and
the candidate runs too. `WorkOrderCountByStatusQuery` is cheap (one column load), but treat teeing
as a temporary, observability-only switch — leave it disabled in steady-state production and turn it
on for a bounded window to validate the candidate before any cutover.

## Integration test results

`WorkOrderCountByStatusCandidateTests` seeds work orders across several statuses and asserts the
candidate's `CountAsync` result `ShouldBe` the control handler result (dictionaries equal).
`StatusCountsTeeBehaviorTests` asserts:

- disabled -> returns the control, candidate not used;
- enabled + equal data -> returns the control, no `TeeMismatch` warning;
- enabled + hand-made control that differs from the database -> still returns the control and logs
  a `TeeMismatch` warning.
