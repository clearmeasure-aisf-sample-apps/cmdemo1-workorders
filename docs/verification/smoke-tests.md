# Post-deploy smoke tests

Live smoke verification of a deployed Work Orders app: it hits the running
service and confirms the key endpoints respond, without needing any local build.

## What is checked

`scripts/smoke/smoke-checks.json` lists the checks. The first run of the Octopus
pipeline covers the five entries below:

| Name | Path | Expectation |
|---|---|---|
| `health` | `/_healthcheck` | HTTP 200, first line `Healthy` |
| `ping` | `/api/ping` | HTTP 200, first line `pong` |
| `version` | `/_version` | HTTP 200, JSON has a non-empty `version` property |
| `build` | `/_build` | HTTP 200, JSON has a non-empty `version` property |
| `home` | `/` | HTTP 200, body contains `_framework/blazor.webassembly.js` |

Only `name`, `path`, `expectStatus` and exactly one of `expectFirstLine` /
`expectBodyContains` / `expectJsonProperty` are used; everything else in the
file is ignored.

## When it runs

The Octopus post-deploy step (`CallHealthCheckEndpoint.ps1`,
`src/UI/Server/CallHealthCheckEndpoint.ps1`) calls the smoke script with the
base URL of the deployed app. If any check fails before the deadline, the
deployment is marked failed.

## How to run

```bash
pwsh scripts/smoke/Invoke-PostDeploySmokeTests.ps1 -BaseUrl https://<app>
```

Exit code: `0` when every check passes, `1` otherwise. Each check prints
`PASS <name>` or `FAIL <name>: <short reason>`.

## How to add a check

Append one object to `scripts/smoke/smoke-checks.json` with the same shape:

```json
{ "name": "example", "path": "/api/example", "expectStatus": 200, "expectFirstLine": "ok" }
```

The loop retries until the check passes or the deadline is reached, so no
special warm-up handling is needed for a new check.

## Findings (no correctness bug)

Verified on a stub server: the OLD script did NOT pass on "Unhealthy".
`.NET String.Contains` is case-sensitive, so "Unhealthy" does not contain
"Healthy", and a real Unhealthy response is HTTP 503, which made
`Invoke-WebRequest` throw. There was no false-pass bug.

The real weaknesses, now fixed:

1. A fixed 90 s sleep then a single attempt: a slow cold start (>90 s) fails
   the deploy spuriously, and a fast one wastes ~85 s. Now the script polls
   every 10 s up to 300 s.
2. `Contains` matched "Healthy" anywhere in the body. Now the first line must
   equal "Healthy" exactly (`-ceq`).
3. Only `/_healthcheck` was checked. The new script also checks ping, version,
   build and the WASM host page.

## Tests

- Unit: `src/UnitTests/Smoke/SmokeChecksFileTests.cs` — 6 test methods, 13
  test cases; all pass (validates the JSON shape and the health-check
  script's exact-line comparison).
- Integration: `src/IntegrationTests/Api/PostDeploySmokeTests.cs` — 5 cases,
  one per check, via `[TestCaseSource]`, `[Explicit("Starts full app")]`.

This complements the acceptance `[Category("Smoke")]` set
(`src/AcceptanceTests/README.md`), which needs a browser; this check runs
from the deploy step with only pwsh.

## Results (in-process run)

The in-process integration run hosts UI.Server with
`DiagnosticsWebApplicationFactory`:

- `health`, `ping`, `version`, `build` pass (HTTP 200, exact first line /
  JSON property verified). The health endpoint reports Healthy in-process;
  no Degraded state was observed here.
- `home` fails in-process: the test host returns HTTP 404 for `/` because
  the test host does not publish the UI.Client `wwwroot` content
  (the WASM host page). The check is kept as-is for the deployed app, where
  `/` serves `index.html`.

## Where it runs
- **Pull requests:** `SmokeChecksFileTests` runs in the unit-test step and validates `scripts/smoke/smoke-checks.json`.
- **On demand against a deployed app:** start the **Verification (extended)** workflow (`.github/workflows/verification-extended.yml`) with `base_url` set. Its `Post-deploy smoke checks` job runs `Invoke-PostDeploySmokeTests.ps1` against that URL. With no URL, the job is skipped. It is never a required pull-request check.
