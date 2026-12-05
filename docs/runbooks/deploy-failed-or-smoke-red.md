# Deploy failed or smoke tests red after deploy

## Symptoms
- A Deploy workflow run is red on master (TDD, UAT, or Prod job failed).
- After a deploy, the Playwright smoke/acceptance set in that environment is red.
- Octopus release step errors, e.g. `Release 'x.y.z' already exists` (version collision), or FQDN lookup `AuthorizationFailed`.

## Impact
- The release did not reach the environment (or reached it unverified); users may run an old or broken build; promotion is blocked.

## Triage
1. `gh run list --branch master` and `gh run view <run-id> --log-failed` — identify which job failed (TDD, UAT, Prod) and the error text.
2. Open the Octopus project/environment for `<env>` — check the last release, its version, and whether the Octopus deploy step actually succeeded (a FQDN lookup failure is non-blocking by design since the 2026-08-21 fix; Octopus gates real deploy success).
3. `curl -s -w "%{http_code}\n" https://<env-host>/_healthcheck` — after a deploy, confirm the live revision answers Healthy or Degraded and read the `/_build` version to verify which image is running.

## Fix
- Octopus version collision -> bump or mask the release version scheme so it is unique.
- Playwright browser-cache corruption (ARM64/x64 mismatch) -> clear the CI browser cache and re-run; the fix class is cache architecture.
- TDD acceptance failures -> fix the acceptance failure; UAT/Prod skip by design when TDD is red (stage gating).
- FQDN `AuthorizationFailed` -> grant the service principal `Microsoft.App/containerApps/read` for the environment's resource group; the lookup stays non-blocking.

## Escalate
If the red run is not one of the known failure modes (Playwright cache, version collision, FQDN RBAC, acceptance failures), raise an issue per [../support.md](../support.md) with the run id and error text.

## Related
- [DeployFailure-2026-08-21](../../arch/DeployFailure-2026-08-21.md) — the real post-mortem with the three failure modes.
- [ops/release-flow.md](../ops/release-flow.md) — tdd -> uat -> prod promotion stages.
- [environments.md](../environments.md) — environment names.
