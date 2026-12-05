# Game day

A drill proving an on-call person who did **not** build the app can recover using only these runbooks. Someone breaks TDD deliberately; the responder uses only the index ([README.md](README.md)) and the linked runbooks to detect and fix it. Record the timings below.

## Breaking scenarios (pick one; each must be detectable by a runbook signal)
1. Turn a feature flag off (e.g. `ai-assistant`) via Octopus for tdd -> signal: `feature-flag-misconfigured`.
2. Point the LLM endpoint setting at a bad host (`AI_OpenAI_Url`) -> signal: `llm-endpoint-unhealthy`.
3. Scale the container app to 0 replicas -> signal: `container-app-not-starting`.

## Procedure
1. Break TDD with one scenario (no other changes).
2. The responder, with no prior context, follows the matching runbook from the index: runs its 3 triage steps exactly as written.
3. The responder applies the runbook's Fix action until `/_healthcheck` (or the relevant signal) is clear.
4. Record detection and recovery times.

## Results (fill in per scenario)

| Scenario | Time-to-detect | Time-to-recover | Runbook used | Notes |
|---|---|---|---|---|
| Feature flag off | — | — | `feature-flag-misconfigured` | — |
| Bad LLM host | — | — | `llm-endpoint-unhealthy` | — |
| Container app scaled to 0 | — | — | `container-app-not-starting` | — |

Time-to-detect = minutes from the break to when the runbook triage identifies the failing signal.
Time-to-recover = minutes from the break to when the signal is clear again.

## Related
- [environments.md](../environments.md) — TDD/UAT/Production.
- [feature-flags.md](../feature-flags.md) — flag keys and evaluation.
- [health-endpoints.md](../health-endpoints.md) — `/_healthcheck` semantics.
- [DeployFailure-2026-08-21](../../arch/DeployFailure-2026-08-21.md) — real failure-mode examples.
