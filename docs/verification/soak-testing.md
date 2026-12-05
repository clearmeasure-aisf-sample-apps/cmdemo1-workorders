# Soak testing

## Purpose

Steady moderate load for a long time, to find growth (memory leak, threads, connections) that short load tests miss.

## How it works

`scripts/perf/k6/soak.js` has two scenarios with exec functions:

- `load` — constant-arrival-rate of `RATE`/s (default 30) over the five api-latency endpoints.
- `sampler` — one GET `/_telemetry` every 10 s, recording Gauges `working_set_mb`, `gc_heap_mb`, `threads` (plus `*_first`).

The summary prints first/last/min/max/growth and writes `scripts/perf/k6/results/soak-latest.json`. Thresholds: `http_req_failed` < 1%, p95 < 500 ms.

## How to run

```
dotnet build src/ChurchBulletin.sln -c Release
pwsh scripts/perf/Run-PerfLocal.ps1 -Script soak.js -Duration 10m   # default 30m
```

For an 8 h overnight soak, run against a non-production environment, with approval:

```
BASE_URL=https://<host> k6 run scripts/perf/k6/soak.js
```

How to read growth: a one-off rise that levels off is warm-up or GC; a steady rise across the whole run that does not drop after a full GC is a leak candidate. Repeat with a longer duration before calling it a leak.

## Results (local run, 2026-12-03, 10 minutes, 30/s)

Requests 17,106, failed 0, p95 14.1 ms, p90 8.6 ms, median 2.0 ms, max 19.3 s (one outlier while the shared box was busy), 956 dropped iterations (the box was running other builds).

| Metric | First | Last | Min | Max | Growth |
|---|---|---|---|---|---|
| Working set (MB) | 215 | 215 | 182 | 235 | 0 |
| GC heap (MB) | 42 | 52 | 25 | 73 | +10 |
| Threads | 8 | 9 | 5 | 19 | +1 |

Conclusion: no steady growth, so no leak found in 10 minutes. Not a bug.

## Findings

- Development local telemetry volume: the Development-only LocalTelemetryFileWriter records every single metric measurement (dominated by `aspnetcore.memory_pool.*` events) as one JSONL line. It has a per-file size cap (100 MB, rolling) but no total cap, only a retention in days. Measured: 313 MB in this 10-minute run; 5.3 GB in a 10-minute run where a script bug made it fire about 295,000 requests; an earlier run filled 11 GB under `src/UI/Server/bin/.../logs` and nearly filled the disk. `Run-PerfLocal.ps1` now points `LocalTelemetry__LogDirectory` at a temp dir and prints how much was written. Suggested follow-up: a total-size cap or an instrument filter in LocalTelemetryFileWriter.
- Fixed during development (script bugs, not product bugs): `-Duration` was set after k6 ran; the sampler scenario ran the load function in a tight loop and its per-VU samples never reached `handleSummary`.
- Contention caveat: an earlier run on a heavily loaded box reached p95 895 ms with 6,950 dropped iterations, which was box load, not the app. Run soak tests on a quiet machine.

PASS

## Where it runs
Nightly and on demand, in the `k6 soak with resource sampling (short)` job of **Verification (extended)** (`.github/workflows/verification-extended.yml`). The job builds UI.Server, installs k6 and runs `Run-PerfLocal.ps1 -Script soak.js -Duration 5m`; the job fails when a threshold fails. It also runs on pull requests that change that workflow. It is never a required pull-request check. The full 30-minute (or longer) soak stays a manual step.
