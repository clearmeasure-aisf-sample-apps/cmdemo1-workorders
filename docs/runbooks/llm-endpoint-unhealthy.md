# LLM endpoint unhealthy / AI chat failing

## Symptoms
- `/_healthcheck/detailed` shows the `LlmGateway` entry `Degraded` or `Unhealthy`.
- AI Agent (`/ai-agent`) and work-order chat do not answer; chat requests error.
- `/_healthcheck` may read `Degraded` (HTTP 200) when only the LLM check is degraded.

## Impact
- AI features (chat, auto-reformat, AI bot worker, translation) stop working; core work-order operations still run.

## Triage
1. `curl -s https://<env-host>/_healthcheck/detailed` — read the `LlmGateway` entry status and detail (unconfigured client, bad URL, or call failure).
2. `curl -s "https://<env-host>/api/features/flags"` — confirm the `ai-assistant` flag (and its children) are on in this environment; a 403 naming `ai-assistant` means the flag is off.
3. Check the environment's LLM configuration: `AI_OpenAI_Url`, `AI_OpenAI_ApiKey`, `AI_OpenAI_Model` must be set for that environment (values come from the platform; never print them).

## Fix
- Unconfigured client (`Degraded`) -> set the `AI_OpenAI_*` values for `<env>` in the platform variables and redeploy; TDD having it while UAT/Prod do not is the known case from the 2026-08-21 post-mortem.
- Bad `AI_OpenAI_Url` -> correct the host and verify outbound HTTPS egress from the container app.
- `ai-assistant` flag off -> see [feature-flag-misconfigured](feature-flag-misconfigured.md).

## Escalate
If the entry stays Unhealthy with correct configuration (e.g. provider-side outage or egress block), raise an issue per [../support.md](../support.md) with the environment and timestamp.

## Related
- [health-endpoints.md](../health-endpoints.md) — `LlmGateway` check in `/_healthcheck`.
- [feature-flags.md](../feature-flags.md) — `ai-assistant` parent flag and Wave 3 children.
- [DeployFailure-2026-08-21](../../arch/DeployFailure-2026-08-21.md) — residual LlmGateway config gap (#9016).
