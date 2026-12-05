# App health check failing (`/_healthcheck` Unhealthy, HTTP 503)

## Symptoms
- `GET https://<env-host>/_healthcheck` answers HTTP 503 with the first line `Unhealthy`.
- The detailed view `/_healthcheck/detailed` (JSON) names the failing health check entries.

## Impact
- The Front Door / load balancer and the Deploy workflow health gate treat `Unhealthy` as broken; the environment serves errors to users and may not promote.
- Any dependent failure (DB, LLM, container) shows up here first.

## Triage
1. `curl -s -w "%{http_code}\n" https://<env-host>/_healthcheck` — confirm 503 and read the status word.
2. `curl -s https://<env-host>/_healthcheck/detailed` — read which health check entries are `Unhealthy` or `Degraded` (database, LLM gateway, API, server).
3. Open the Octopus project/environment for `<env>` (tdd, uat, prod) and check the last deploy: which release and container app revision is live.

## Fix
- A named `DataAccess` entry -> see [database-unreachable](database-unreachable.md).
- A named `LlmGateway` entry -> see [llm-endpoint-unhealthy](llm-endpoint-unhealthy.md).
- Revision crash-looping -> see [container-app-not-starting](container-app-not-starting.md).
- Process-level entries (needs reboot, thread count) -> redeploy the container app revision or recycle the instance.

## Escalate
If the failing entry is not one of the known checks, or the fix does not clear it after a redeploy, raise an issue per [../support.md](../support.md) with build number, environment, and UTC timestamp.

## Related
- [health-endpoints.md](../health-endpoints.md) — endpoint semantics (Healthy/Degraded/Unhealthy, `databaseVersion`).
- [DeployFailure-2026-08-21](../../arch/DeployFailure-2026-08-21.md) — real post-mortem of a deploy health-check failure window.
- [environments.md](../environments.md) — TDD/UAT/Production names.
