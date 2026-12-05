# Load testing (k6)

A load-testing example that finds the **throughput knee** (where latency bends and requests
start dropping) rather than measuring per-request latency budgets. Complements
`performance.md` (latency-budget scenario) with a `ramping-arrival-rate` scenario.

- Scenario: `scripts/perf/k6/load-ramp.js` (helper: `scripts/perf/k6/lib/config.js`)
- Local runner: `scripts/perf/Run-PerfLocal.ps1` (add `-Script load-ramp.js`; default stays `api-latency.js`)
- Machine-readable results: `scripts/perf/k6/results/load-latest.json` (gitignored)

## How it differs from the latency test

| | Latency test (`api-latency.js`) | Load test (`load-ramp.js`) |
|---|---|---|
| Executor | `constant-vus` (5 VUs) | `ramping-arrival-rate` |
| Goal | per-request p(95) budgets per endpoint | throughput knee: where latency bends / iterations drop |
| Mix | 5 endpoints, uniform random | search + employees only, 70/30 mix |
| Thresholds | `http_req_failed` <1%, per-endpoint p95 | `http_req_failed` <1%, `http_req_duration` p95<800ms, `dropped_iterations` <100 |

## The ramp

`ramping-arrival-rate`, `startRate` 20/s, `preAllocatedVUs` 50, `maxVUs` 300. Stages (each
`STAGE`, default 30s, overridable via `PEAK` / `STAGE`):

| Stage | start → target |
|---|---|
| 1 | 20 → 100/s |
| 2 | 100 → 300/s |
| 3 | 300 → 600/s |
| hold | 600 → 600/s |

Total 120s. The knee shows up as the p95 latency climbs and `dropped_iterations` starts
counting once the VU pool (300) can no longer sustain the 600/s arrival rate.

## Run locally

Prerequisite: Release build (`dotnet build src/ChurchBulletin.sln -c Release`). The runner builds
nothing; it starts `src/UI/Server` the way `src/AcceptanceTests/ServerFixture.cs` does —
`dotnet run --no-build -c Release` on `http://127.0.0.1:5080`, `ASPNETCORE_ENVIRONMENT=Development`,
SQLite `Data Source=` (schema created by `TestingDatabaseStartupFilter`), `ApiKeyAuthentication__Enabled=false`,
`DISABLE_AUTO_CANCEL_AGENT=true`. It waits for `/_healthcheck`, seeds 25 employees + 250 work
orders via `/api/test-support`, runs k6, stops the server, and returns k6's exit code.

```powershell
pwsh scripts/perf/Run-PerfLocal.ps1 -Script load-ramp.js
```

## Run against a deployed environment

**Warning: never run this against production without approval.** The production API rate limiter
is **100 permits / 60s per client** (`ApiRateLimiting`), and this scenario drives 600/s from a
single k6 client. A single-client load test against a deployed environment measures the
**limiter** (429s), not the app. Against a deployed env, either raise
`ApiRateLimiting__PermitLimit` / use many clients, or expect 429s above the per-client budget.

```bash
BASE_URL=https://<host> k6 run scripts/perf/k6/load-ramp.js
# override rates/durations:
BASE_URL=https://<host> k6 run --env PEAK=200 --env STAGE=30s scripts/perf/k6/load-ramp.js
```

## Results (this run)

Run of 2026-12-03, `Run-PerfLocal.ps1 -Script load-ramp.js` (SQLite, fresh DB, 25 employees +
250 work orders, 120s ramp to 600/s, `preAllocatedVUs` 50 / `maxVUs` 300):

- Achieved rps: **295.1/s average** (35,406 requests over 120s); the arrival rate reached the
  600/s target (k6 reported 600.00 iters/s in the final stage), but VUs capped at 300 so the
  *sustained* throughput sat below 600/s.
- p50 = 285.0 ms, p95 = 783.7 ms (p99 not tracked).
- Failed requests: 0 (0.00%), inside `http_req_failed` <1%.
- Dropped iterations: **3,893** (threshold `<100` **failed**) — the throughput knee: once
  600/s arrival exceeds what 300 VUs can complete, iterations are dropped and p95 bends up
  to ~784 ms.

Reading the knee: at 5 VUs (`api-latency.js`) search answers in single-digit milliseconds. Here p50 is 285 ms, so the server itself is saturated, not k6: by Little's law 300 VUs at ~285 ms could issue ~1,000 requests/s, yet only ~295/s completed. On this box, with one UI.Server process on SQLite, sustained throughput for this search/employees mix tops out at roughly **300 requests/s**. Above that, requests queue, latency climbs toward the 800 ms p95 budget, and k6 drops iterations it has no free VU for. With the default 600/s peak the `dropped_iterations` threshold is expected to fail locally; that failure is the knee.

## Bugs found

None. The run exercises **unmodified production code** and nothing failed (0 errors, 0 5xx).

## Findings

- Single-process capacity on SQLite is about 300 req/s for this mix (box numbers, not production sizing). The deployed container (maxReplicas 1, see `canarying.md`) has one replica, so this ceiling matters there too, on SQL Server instead of SQLite.
- No 429s locally, because the rate limiter is off in Development. Against a deployed environment, the per-client limiter caps a single k6 client at 100 req/60 s.

## Where it runs
Nightly and on demand, in the `k6 load ramp` job of **Verification (extended)** (`.github/workflows/verification-extended.yml`). The job builds UI.Server, installs k6 and runs `Run-PerfLocal.ps1 -Script load-ramp.js` with `PEAK=200` and `STAGE=20s`, because a hosted runner is smaller than the box the 600 req/s peak was sized on. The job fails when a threshold fails. It also runs on pull requests that change that workflow. It is never a required pull-request check. Full-peak runs stay a manual step.
