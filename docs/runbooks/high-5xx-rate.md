# High 5xx rate / exceptions

## Symptoms
- `/_telemetry` reports a high `process.exceptionsPerMinute` and elevated request-error counts.
- Users see HTTP 500s or the `/Error` page on many requests.
- `/_healthcheck` may still read Healthy if the failure is request-scoped, not dependency-scoped.

## Impact
- Real user requests fail; the process is consuming CPU on exception handling; possible cascading DB or LLM failures.

## Triage
1. `curl -s https://<env-host>/_telemetry` — read `requests` (error counts, p95) and `process.exceptionsPerMinute` over the rolling 60 s window.
2. `curl -s https://<env-host>/_healthcheck/detailed` — rule out the dependency checks (database, LLM, server) so a 5xx wave is not just a broken dependency.
3. Open the Octopus environment for `<env>` and check the last deploy and any recent release change; correlate the 5xx onset with a deploy time.

## Fix
- Exception spike starting at a deploy time -> redeploy the previous good release (see [deploy-failed-or-smoke-red](deploy-failed-or-smoke-red.md)).
- Sustained exceptions from one area -> reproduce the failing request locally (`dotnet run` in `src/UI/Server`) and fix the handler/query path in Core/DataAccess.
- `process` vitals abnormal (cpu, memory, inFlight) -> scale out the container app or recycle instances.

## Escalate
If the spike persists after redeploy and the health checks are healthy, raise an issue per [../support.md](../support.md) with the telemetry numbers and UTC window.

## Related
- [build-facts-and-live-telemetry.md](../conventions/build-facts-and-live-telemetry.md) — `/_telemetry` counters and `exceptionsPerMinute` semantics.
- [health-endpoints.md](../health-endpoints.md) — Healthy/Degraded/Unhealthy.
- [environments.md](../environments.md) — which environment is affected.
