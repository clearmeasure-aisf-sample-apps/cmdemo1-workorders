# Feature flag misconfigured

## Symptoms
- `GET https://<env-host>/api/features/flags` returns a flag map that is not what the environment should have (a flag on that should be off, or off that should be on).
- An endpoint gated by a flag answers `403` with `application/problem+json` naming the disabled feature when it should be available.
- A child flag (e.g. `work-order-chat`) is off because its parent `ai-assistant` is off.

## Impact
- Features unexpectedly appear or disappear in the environment; 403s for expected functionality; per-user targeting (UAT) broken.

## Triage
1. `curl -s "https://<env-host>/api/features/flags"` — read the current boolean map for every kebab-case key and compare to the expected catalog values for `<env>`.
2. `curl -s "https://<env-host>/api/diagnostics"` — compare its `featureFlags` map (same values) and note environment name and uptime.
3. Check the Octopus Feature Flags project for `<env>`: for the unexpected key, look at its switch, its rules (context attribute `username` targeting), and whether `Octopus__FeatureFlags__ClientIdentifier` is set in the environment; if not set, check the `FeatureFlags__<key>` environment variable instead.

## Fix
- Wrong Octopus toggle/rule -> set the flag switch and rule to the intended value for `<env>`; no redeploy needed (the app picks up flips within the provider refresh interval).
- Missing `FeatureFlags__<key>` variable (non-Octopus environments) -> set the environment variable and restart the app.
- Child flag off due to a parent off -> enable the parent (`ai-assistant`) first.
- UAT per-user targeting off -> follow the Octopus setup steps in [feature-flags.md](../feature-flags.md) (environment switch on, one rule with `username` one-of).

## Escalate
If the flag map is correct in Octopus but the app answers differently (stale provider cache or misconfigured client identifier), raise an issue per [../support.md](../support.md) with the environment and flag key.

## Related
- [feature-flags.md](../feature-flags.md) — full catalog, evaluation order, per-user targeting.
- [ops/feature-flags.md](../ops/feature-flags.md) — how to flip flags with or without Octopus.
- [environments.md](../environments.md) — TDD/UAT/Production.
