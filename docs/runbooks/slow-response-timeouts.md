# Slow responses (request timeout 503/504)

## Symptoms
- `503` or `504` from the request-timeout middleware on `/api/*` requests.
- `/_telemetry` shows high `p95Ms` for requests or SQL commands.
- The app answers but very slowly; timeouts trip on long-running queries or LLM calls.

## Impact
- Users see timeouts and retries; the process holds in-flight requests, consuming threads and memory.

## Triage
1. `curl -s https://<env-host>/_telemetry` — read `requests.p95Ms`, `sql.p95Ms`, and `process.inFlight` to see which layer is slow.
2. `curl -s https://<env-host>/_healthcheck/detailed` — rule out a degraded dependency (database, LLM) as the slow layer.
3. Reproduce a slow request: `curl -s -m 60 -w "%{http_code}\n" "https://<env-host>/api/work-orders?..."` for a representative query and time it.

## Fix
- Slow SQL -> check the database for missing indexes or a bloated table; the DbUp migrations and query paths in `src/DataAccess/Handlers` are the fix point.
- Slow LLM call -> tune the LLM timeout or endpoint; see [llm-endpoint-unhealthy](llm-endpoint-unhealthy.md).
- `ApiRequestTimeouts` too low for a legitimately long operation -> raise the timeout in the environment configuration and redeploy.
- High `inFlight` with many clients -> scale out the container app.

## Escalate
If p95 is high with healthy dependencies and a normal request mix, raise an issue per [../support.md](../support.md) with the telemetry numbers.

## Related
- [build-facts-and-live-telemetry.md](../conventions/build-facts-and-live-telemetry.md) — p95 and inFlight semantics.
- [health-endpoints.md](../health-endpoints.md) — endpoint behavior.
- [environments.md](../environments.md) — environment names.
