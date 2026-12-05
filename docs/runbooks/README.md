# Runbooks

On-call index: when a signal appears, follow the runbook linked here. Every runbook has a
three-step triage you can run without having built the app. Game-day drill:
[game-day](game-day.md).

| Signal | Where you see it | Runbook |
|---|---|---|
| App health check failing | `/_healthcheck` answers 503 with `Unhealthy` | [app-health-unhealthy](app-health-unhealthy.md) |
| Database unreachable | `DataAccess` entry Unhealthy in `/_healthcheck/detailed`; `databaseVersion: null` | [database-unreachable](database-unreachable.md) |
| LLM endpoint unhealthy / AI chat failing | `LlmGateway` entry Degraded/Unhealthy; AI Agent and work-order chat error | [llm-endpoint-unhealthy](llm-endpoint-unhealthy.md) |
| High 5xx rate / exceptions | `/_telemetry` `process.exceptionsPerMinute` high; `/Error` page shown | [high-5xx-rate](high-5xx-rate.md) |
| Rate limiting 429 spike | 429 with `Retry-After` and `X-RateLimit-Remaining: 0` on `/api/*` | [rate-limit-429-spike](rate-limit-429-spike.md) |
| Deploy failed or smoke tests red after deploy | Deploy workflow run red; smoke Playwright set red | [deploy-failed-or-smoke-red](deploy-failed-or-smoke-red.md) |
| Feature flag misconfigured | `/api/features/flags` map unexpected for the environment; 403 naming a disabled feature | [feature-flag-misconfigured](feature-flag-misconfigured.md) |
| Worker / NServiceBus messages not processed | Assigning a work order to the AI bot has no effect; no Worker activity | [worker-messages-not-processed](worker-messages-not-processed.md) |
| Container app not starting / revision unhealthy | No answer from `/_healthcheck`; revision crash-looping | [container-app-not-starting](container-app-not-starting.md) |
| Slow responses (request timeout 503/504) | 503/504 from the request-timeout middleware on `/api/*`; `/_telemetry` `p95Ms` high | [slow-response-timeouts](slow-response-timeouts.md) |
