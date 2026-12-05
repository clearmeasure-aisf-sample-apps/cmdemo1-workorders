# Performance verification (k6)

Working k6 performance-testing example: a latency-budget scenario for the UI.Server API
surface, runnable locally (one PowerShell command) and against any deployed environment.

- Scenario: `scripts/perf/k6/api-latency.js` (helper: `scripts/perf/k6/lib/config.js`)
- Local runner: `scripts/perf/Run-PerfLocal.ps1`
- Machine-readable results: `scripts/perf/k6/results/latest.json` (gitignored)

## Load model

`constant-vus` at **5 VUs for 30s** (override with `VUS` / `DURATION` env vars), hitting five
representative endpoints in random order, each request checked for HTTP 200 and tagged with an
`ep` tag plus its own `dur_<endpoint>` Trend metric:

| Tag | Request | Notes |
|---|---|---|
| `ping` | `GET /api/ping` | Plain reachability probe (`PingController`) |
| `healthcheck` | `GET /_healthcheck` | Health check incl. database |
| `status-counts` | `GET /api/work-orders/status-counts` | `WorkOrderStatusCountsController` (feature `status-counts-api`) |
| `employees` | `POST /api/blazor-wasm-single-api` → `EmployeeGetAllQuery` | Login list the Search page loads first |
| `search` | `POST /api/blazor-wasm-single-api` → `WorkOrderSpecificationQuery` (no filters) | Default work-order search, same query `WorkOrderSearch.razor.cs` sends |

The single-API requests use the `WebServiceMessage` envelope
(`{"Body": "<JSON request>", "TypeName": "<FullName>, ClearMeasure.Bootcamp.Core"}`), the same
wire format `SingleApiController` binds.

## Latency budgets (k6 thresholds)

| Endpoint | p(95) budget | Overall failure budget |
|---|---|---|
| ping | < 50 ms | `http_req_failed` rate < 1% |
| healthcheck | < 300 ms | |
| status-counts | < 200 ms | |
| employees | < 300 ms | |
| search | < 500 ms | |

k6 exits non-zero when any threshold fails; `Run-PerfLocal.ps1` exits with k6's exit code.

## Run locally

Prerequisite: Release build (`dotnet build src/ChurchBulletin.sln -c Release`). The runner
builds nothing; it starts `src/UI/Server` the way `src/AcceptanceTests/ServerFixture.cs` does —
`dotnet run --no-build -c Release` on `http://127.0.0.1:5080` with `ASPNETCORE_ENVIRONMENT=Development`
and a SQLite `Data Source=` connection string (the server creates/migrates the schema itself via
`TestingDatabaseStartupFilter`), `ApiKeyAuthentication__Enabled=false`, `DISABLE_AUTO_CANCEL_AGENT=true`.
It waits for `/_healthcheck`, seeds 25 employees and 250 work orders through the
`/api/test-support` surface, runs k6, stops the server (by the PID it started), and returns k6's
exit code.

```powershell
pwsh scripts/perf/Run-PerfLocal.ps1
```

## Run against a deployed environment

From the repo root (so `latest.json` lands in `scripts/perf/k6/results/`):

```bash
BASE_URL=https://<host> k6 run scripts/perf/k6/api-latency.js
# more VUs / longer:
BASE_URL=https://<host> k6 run --env VUS=10 --env DURATION=2m scripts/perf/k6/api-latency.js
```

`BASE_URL` defaults to `http://127.0.0.1:5080` when unset.

## Rate limiter note (documented, not disabled)

Production `appsettings.json` enables the API sliding-window rate limiter
(`ApiRateLimiting:Enabled=true`, 100 permits / 60s / 4 segments per client, `QueueLimit=0` →
excess requests get **429**). This scenario's ~100–1500 req/s at 5 VUs is far above that budget
by design; the local runner therefore uses `ASPNETCORE_ENVIRONMENT=Development`, where the
limiter is off by shipped config, so the budgets measure request handling. The limiter and its
defaults are untouched. `GET /api/work-orders/status-counts` is deliberately excluded from the
rate limit by `WorkOrderStatusCountsController` (dashboard polling). Against a deployed
environment the same applies: expect 429s once the per-client budget is exhausted — lower
`VUS`/`DURATION` or raise the deployed `ApiRateLimiting__PermitLimit` for capacity testing.

## Results

Run of 2026-12-03, `Run-PerfLocal.ps1` (SQLite, fresh DB, 25 employees + 250 work orders,
5 VUs × 30s, warmed up by the seed phase; 19,818 requests, 0 failed):

| Endpoint | p50 | p95 | Budget p95 | Result |
|---|---|---|---|---|
| ping | 0.7 ms | 9.5 ms | 50 ms | OK |
| healthcheck | 0.7 ms | 8.5 ms | 300 ms | OK |
| status-counts | 1.7 ms | 13.4 ms | 200 ms | OK |
| employees | 3.8 ms | 23.3 ms | 300 ms | OK |
| search | 14.8 ms | 61.9 ms | 500 ms | OK |

A cold-cache first run (first startup on this machine, no warm-up) measured p95 of 67 ms
(employees), 30 ms (healthcheck), 28 ms (ping), 41 ms (status-counts) and 181 ms (search) —
still inside every budget, with search closest to its 500 ms budget.

## Bugs found

None. All budgets passed on the first real run; no production code change was required.
No N+1, missing `AsNoTracking`, synchronous I/O, or rate-limiter 429s were observed at 5 VUs
(rate limiter is off in the Development environment used locally, see note above).

## Where it runs
Nightly and on demand, in the `k6 latency budgets` job of **Verification (extended)** (`.github/workflows/verification-extended.yml`). The job builds UI.Server, installs k6 and runs `Run-PerfLocal.ps1`; the job fails when a budget fails. It also runs on pull requests that change that workflow. It is never a required pull-request check.
