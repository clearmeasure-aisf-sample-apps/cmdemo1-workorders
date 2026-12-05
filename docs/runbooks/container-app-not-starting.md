# Container app not starting / revision unhealthy

## Symptoms
- No answer from `https://<env-host>/_healthcheck` (connection refused / timeout).
- The Azure Container Apps revision is crash-looping or the replica count is zero.
- After a deploy, the environment serves nothing while Octopus reports the deploy task complete.

## Impact
- The entire environment is down; no users can reach the app until the container app starts.

## Triage
1. `az containerapp list --resource-group <rg>` and `az containerapp revision list -n <app-name>` — identify the app (e.g. `ui-gh`) and its current revision and replica state.
2. `curl -s -m 10 -w "%{http_code}\n" https://<env-host>/_healthcheck` — a timeout/refused answer confirms no live revision answering.
3. `az containerapp revision events -n <app-name>` — read the revision events for crash causes (exit codes, probe failures, image pull errors).

## Fix
- Replica count zero -> scale the app back to at least one replica.
- Crash-looping revision -> redeploy the last known-good release image; check the image pull and startup probes.
- `Degraded` but answering (e.g. LLM unconfigured) is not this signal; see [llm-endpoint-unhealthy](llm-endpoint-unhealthy.md).
- FQDN lookup `AuthorizationFailed` is a deploy-side RBAC issue, not the app being down; grant the service principal `Microsoft.App/containerApps/read`.

## Escalate
If the revision is healthy in Azure but the app still does not answer after scaling and redeploy, raise an issue per [../support.md](../support.md) with the environment and revision name.

## Related
- [DeployFailure-2026-08-21](../../arch/DeployFailure-2026-08-21.md) — FQDN `AuthorizationFailed` RBAC gap (#9011).
- [environments.md](../environments.md) — TDD/UAT/Production and their Azure resource groups.
- [ops/release-flow.md](../ops/release-flow.md) — promotion stages.
