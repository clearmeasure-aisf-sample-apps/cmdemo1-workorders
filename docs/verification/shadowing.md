# Shadow-traffic verification (k6)

Working k6 shadow-traffic example: mirror every request a user makes at a PRIMARY instance to a
SHADOW instance (e.g. a PR build), use only the primary's response, and measure the shadow's
health — shadow errors, status mismatches vs the primary, and shadow latency vs primary latency.

- Scenario: `scripts/shadow/k6/shadow.js`
- Local runner: `scripts/shadow/Start-ShadowPair.ps1`
- Machine-readable results: `scripts/shadow/k6/results/shadow-latest.json` (gitignored)

## What shadowing is (and how it differs from tap compare)

**Shadowing** mirrors live traffic. Each request goes to the primary (the only response the
"user" sees); an identical copy is sent to the shadow, whose response is discarded but measured.
Shadowing watches the shadow's *health* in real time under the same load the primary carries:
does it error, does it disagree with the primary's status, and how does its latency compare.

**Tap compare** (see `docs/verification/` tap tooling) is different: it records request/response
pairs and diffs *bodies* offline. Shadowing does not diff bodies — it answers "is this candidate
build alive and roughly as fast and as healthy as the thing serving users right now?" under live
load. The two are complementary: shadowing catches availability/latency regressions, tap compare
catches response-content regressions.

## Load model

`constant-arrival-rate` at **RATE=20 req/s for DURATION=60s** (override with `RATE` / `DURATION`
env vars). Each iteration picks the next endpoint in round-robin and sends it to both instances in
one `http.batch([primaryReq, shadowReq])`. The primary and shadow requests are byte-identical apart
from the host and the `target` tag (`{target:'primary'|'shadow'}`) plus a shared `ep` tag.

| Tag | Request | Notes |
|---|---|---|
| `ping` | `GET /api/ping` | Plain reachability probe (`PingController`) |
| `healthcheck` | `GET /_healthcheck` | Health check incl. database |
| `status-counts` | `GET /api/work-orders/status-counts` | `WorkOrderStatusCountsController` |
| `employees` | `POST /api/blazor-wasm-single-api` → `EmployeeGetAllQuery` | Login list the Search page loads first |
| `search` | `POST /api/blazor-wasm-single-api` → `WorkOrderSpecificationQuery` (no filters) | Default work-order search |

Only the **primary** response is `check()`ed (status 2xx). The shadow response is never checked by
the user path; it feeds the shadow-specific metrics.

## Metrics and thresholds

| Metric | Type | Meaning | Threshold |
|---|---|---|---|
| `http_req_failed{target:primary}` | built-in, tagged | primary non-2xx rate | `rate<0.01` |
| `shadow_errors` | Rate | shadow status >= 500 or 0 (connection failure) | `rate<0.01` |
| `shadow_status_mismatch` | Rate | shadow status != primary status | `rate<0.01` |
| `primary_duration` | Trend | primary request latency | — |
| `shadow_duration` | Trend | shadow request latency | — |
| `shadow_requests` | Counter | total mirrored requests | — |

k6 exits non-zero when any threshold fails; `Start-ShadowPair.ps1` exits with k6's exit code.

## Safety rules

Shadow traffic is safe **only** when the shadow can never mutate real state:

- **The shadow must be read-only or use its own database.** The local runner gives each instance
  its own temp SQLite DB, so the two never share state. Against real environments, point the shadow
  at an isolated database, never the primary's.
- **Never mirror write requests.** This scenario intentionally only uses **read** requests (GETs and
  the read-only single-API queries). Do not add POSTs/PUTs/deletes that write state to the shadow.
- **Never point `SHADOW_URL` at production data.** The shadow is a candidate (e.g. a PR build); the
  primary is the thing serving users.

## Run locally (self-shadow sanity run)

Prerequisite: Release build (`dotnet build src/ChurchBulletin.sln -c Release`). The runner builds
nothing. It starts **two** `UI.Server` instances the way `scripts/perf/Run-PerfLocal.ps1` does —
`dotnet run --no-build -c Release` with `ASPNETCORE_ENVIRONMENT=Development`, API key auth off,
auto-cancel agent off — on `http://127.0.0.1:5111` (primary) and `http://127.0.0.1:5112` (shadow),
each with its own temp directory for the SQLite DB and `LocalTelemetry__LogDirectory`. It waits for
both `/_healthcheck`, seeds 25 employees and 250 work orders into each through `/api/test-support`,
runs k6, stops both servers (by the PIDs it started, `pkill -P`), and returns k6's exit code.

```powershell
pwsh scripts/shadow/Start-ShadowPair.ps1
```

By default the shadow is the same `src/UI/Server` as the primary — a self-shadow sanity run that
should show ~0% shadow errors and ~0% mismatch.

## Shadow a PR build from another worktree

Build the candidate in its own worktree first, then pass it to the runner:

```powershell
# in the PR worktree, once:
dotnet build src/ChurchBulletin.sln -c Release

# in this worktree (or the primary's):
pwsh scripts/shadow/Start-ShadowPair.ps1 -ShadowProject /path/to/pr-worktree/src/UI/Server
```

`-ShadowProject` defaults to this repo's `src/UI/Server` (self-shadow). Relative paths are resolved
against the repo root; absolute paths are used as-is. The primary is always this repo's
`src/UI/Server`. A status mismatch or rising shadow error rate against a healthy primary is your
signal that the candidate regressed.

## Results

Run of 2026-12-03, `Start-ShadowPair.ps1` self-shadow (two identical `UI.Server` instances, SQLite,
fresh temp DBs each, 25 employees + 250 work orders each, 20 req/s × 60s = 1200 mirrored requests,
warm after the seed phase):

| Metric | Value | Threshold | Result |
|---|---|---|---|
| primary p95 | 2.6 ms | — | — |
| shadow p95 | 2.9 ms | — | — |
| shadow error rate | 0.00 % | < 1 % | OK |
| shadow status mismatch rate | 0.00 % | < 1 % | OK |
| primary failures (tagged) | 0 | < 1 % | OK |

All thresholds passed on the first real run; k6 exited 0. Shadow latency tracked primary latency
within ~0.3 ms, as expected for two identical builds on the same machine.

## Findings

- **k6 v1 has no `http.Response.asRequest()`.** The first draft of `shadow.js` tried to build the
  batch pair from `http.get(...).asRequest()` and failed with `TypeError: Object has no member
  'asRequest'` on every iteration (0 requests actually sent, 1200 errored iterations). Fixed by
  constructing raw batch request objects (`{method,url,body,headers,tags}`) directly — the same
  shapes `postSingleApi` in `scripts/perf/k6/lib/config.js` puts on the wire. This is a
  hardening of the scenario, not a product bug: no production code is involved.
- **k6 Counter summary value is under `values.count`, not `values.value`.** The handleSummary
  initially read `.value` and reported "of 0" mirrored requests. Fixed to `.count`. Also a scenario
  bug, not a product bug.

No production code change was required; both findings were in the new k6 scenario itself.

## Where it runs
Nightly and on demand, in the `Shadow traffic` job of **Verification (extended)** (`.github/workflows/verification-extended.yml`). The job builds UI.Server, installs k6 and runs `Start-ShadowPair.ps1` as a self-shadow sanity run (60 s at 20 req/s); the job fails when a threshold fails. It also runs on pull requests that change that workflow. It is never a required pull-request check. Shadowing a real PR build against another worktree stays a manual step (see above).
