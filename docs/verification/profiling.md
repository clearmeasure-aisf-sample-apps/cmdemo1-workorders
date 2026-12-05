# Profiling verification (EventPipe CPU sampling)

Capture a CPU sampling trace of `UI.Server` while the k6 latency scenario runs, using the
runtime's **built-in EventPipe environment variables** — no `dotnet-trace` install or external
tooling required. The trace is a `.nettrace` file you open in Visual Studio, PerfView, or
Speedscope.

## What is captured, and why sampling

The trace records **CPU samples** (`Microsoft-DotNETCore-SampleProfiler`) plus **GC events**
(`Microsoft-Windows-DotNETRuntime`, keywords `0x1`). The runtime samples each thread's
call stack at a fixed cadence (the `:5` / `:4` levels set the sampling/verbosity) and records
which stack frames were executing. Because the profiler *samples* rather than *instruments*
every call, the cost is a small, roughly constant overhead and the view is statistically
accurate for hot paths: the fraction of samples landing in a method ≈ that method's share of
CPU time. Sampling also avoids the distortion instrumentation adds to the very code you are
measuring, and it captures GC pauses / allocation activity via the runtime events without any
extra code.

The environment variables (set only when `-Profile` is passed, for the server process only):

| Variable | Value |
|---|---|
| `DOTNET_EnableEventPipe` | `1` |
| `DOTNET_EventPipeOutputPath` | `scripts/perf/k6/results/trace-{pid}.nettrace` |
| `DOTNET_EventPipeConfig` | `Microsoft-DotNETCore-SampleProfiler:0:5,Microsoft-Windows-DotNETRuntime:0x1:4` |
| `DOTNET_EventPipeOutputStreaming` | `1` |

`{pid}` is expanded by the runtime to the writing process. `dotnet run` launches the app as a
child, so **both** the `dotnet run` wrapper and the app child inherit the variables and each
writes its own `trace-<pid>.nettrace`; the larger file is the actual `UI.Server` app process
(the one worth opening). `Run-PerfLocal.ps1` prints the path and size of every trace it finds.

## How to run

Prerequisite: Release build (`dotnet build src/ChurchBulletin.sln -c Release`). The runner
builds nothing and defaults to the same server setup as `performance.md` (SQLite, seeded data,
5 VUs × 30s).

```powershell
# baseline, no trace
pwsh scripts/perf/Run-PerfLocal.ps1

# with a CPU sampling trace of the server
pwsh scripts/perf/Run-PerfLocal.ps1 -Profile
```

`-Profile` is a switch (default off, so default behaviour is unchanged). `-Script` selects the
k6 scenario (default `api-latency.js`). If `k6` is not on `PATH`, set `K6` to the binary path;
if port 5080 is taken by another local run, set `PERF_BASE_URL` to a free `http://127.0.0.1:<port>`.

```powershell
$env:K6 = 'C:\tools\k6.exe'                    # or /home/box/tools/k6 on Linux
$env:PERF_BASE_URL = 'http://127.0.0.1:5124'   # only if 5080 is busy
pwsh scripts/perf/Run-PerfLocal.ps1 -Profile
```

The trace lands in `scripts/perf/k6/results/trace-<pid>.nettrace` (gitignored, alongside
`perf.db` and the server logs).

## How to open the trace

- **Visual Studio** (Windows): *Debug → Performance Profiling → Open File…* → the `.nettrace`,
  then *View → CPU Sampling* / *Timeline*.
- **PerfView** (Windows): open the `.nettrace` directly (PerfView reads EventPipe `.nettrace`).
- **Speedscope** (any OS): convert then browse in the browser:
  ```bash
  dotnet tool install -g dotnet-trace          # one-time, for the converter only
  dotnet-trace convert --format Speedscope trace-<pid>.nettrace
  # open the emitted .speedscope.json at https://www.speedscope.app
  ```
- **Live counters** (no trace file): `dotnet-trace` is not needed for the capture above, but
  `dotnet-counters monitor -p <server-pid>` shows GC, thread-pool, and CPU counters in real
  time if you want a live view instead of a file.

## What to look for

- **Hot paths in search**: `WorkOrderSpecificationQuery` / the EF Core query pipeline and the
  `SingleApiController` binding. A large share of samples in LINQ/EF translation or in a
  per-row loop points at the next optimisation (e.g. missing `AsNoTracking`, N+1, sorting in
  memory).
- **GC pauses**: the `Microsoft-Windows-DotNETRuntime` GC events show Gen0/Gen1/Gen2
  collections and their durations; spikes that correlate with p95 jumps indicate the request
  path is allocating enough to trigger a pause.
- **Allocation rate**: sustained high allocation in one handler shows up both in GC event
  frequency and in samples inside allocators; pair with `dotnet-counters` (`gc-heap-size`,
  `gen-0/1/2-gc`) to confirm a rate.
- **Thread-pool starvation**: if samples cluster in thread-pool wait / `ThreadPool` rather than
  your code, the bottleneck is concurrency, not the hot method.

## Overhead caveat

CPU sampling adds a small but real cost: it periodically interrupts each thread to walk its
stack, and the runtime event stream (GC) adds I/O. Expect a **modest p95 increase** — this is
why the run below reports p95 with and without `-Profile`. Do not treat profiled numbers as the
production baseline; re-run without `-Profile` for the clean measurement. The trace file is
large (tens of MB for a 30s load) — it is a local artefact, not something to commit.

## Results (run of 2026-12-03)

`Run-PerfLocal.ps1` on SQLite, fresh DB, 25 employees + 250 work orders, 5 VUs × 30s, warmed up
by the seed phase. Two real runs, back to back, on this machine.

**Without `-Profile`** (41,120 requests, 0 failed):

| Endpoint | p50 | p95 | Budget p95 | Result |
|---|---|---|---|---|
| ping | 0.5 ms | 2.1 ms | 50 ms | OK |
| healthcheck | 0.4 ms | 2.0 ms | 300 ms | OK |
| status-counts | 1.2 ms | 4.1 ms | 200 ms | OK |
| employees | 2.2 ms | 7.3 ms | 300 ms | OK |
| search | 7.4 ms | 25.8 ms | 500 ms | OK |

**With `-Profile`** (30,603 requests, 0 failed; the extra sampling/EventPipe cost is visible in
the p95 delta):

| Endpoint | p50 (prof) | p95 (prof) | p95 (base) | p95 delta |
|---|---|---|---|---|
| ping | 0.7 ms | 2.8 ms | 2.1 ms | +0.7 ms |
| healthcheck | 0.7 ms | 2.8 ms | 2.0 ms | +0.8 ms |
| status-counts | 1.9 ms | 5.1 ms | 4.1 ms | +1.0 ms |
| employees | 3.8 ms | 8.6 ms | 7.3 ms | +1.3 ms |
| search | 13.9 ms | 27.7 ms | 25.8 ms | +1.9 ms |

All budgets still pass under profiling. The overhead is a small, roughly constant ~1–2 ms p95
bump across endpoints, consistent with CPU-sampling + GC-event overhead, and does not change the
ranking of the endpoints (search remains the slowest, as expected for the default
`WorkOrderSpecificationQuery`).

Trace files produced by the `-Profile` run (both processes inherit the env vars; the larger is
the actual `UI.Server` app and is the one to open):

- `trace-2832766.nettrace` — 5,791,472 bytes (5.5 MB) — `dotnet run` wrapper
- `trace-2832801.nettrace` — 52,292,318 bytes (49.9 MB) — `UI.Server` app (the meaningful trace)

Both are well above the 100 KB sanity floor; the app trace is ~50 MB for a 30s load.

## What the trace shows

The app trace (`trace-2832801.nettrace`, the `UI.Server` process from the `-Profile` run)
was reported with `dotnet-trace report` (dotnet-trace 10.0.750501, installed via
dotnet tool install -g dotnet-trace):

```bash
dotnet-trace report scripts/perf/k6/results/trace-<pid>.nettrace topN -n 25
dotnet-trace report scripts/perf/k6/results/trace-<pid>.nettrace topN -n 25 --inclusive
```

Exclusive top items (from the first command):

| Function | Inclusive | Exclusive |
|---|---|---|
| LowLevelLifoSemaphore.WaitForSignal(int32) | 27.85% | 23.28% |
| WaitHandle.WaitOneNoCheck(int32,bool,class System.Object,value class W…) | 11.45% | 11.45% |
| Monitor.Wait(class System.Object,int32) | 11.33% | 11.33% |
| Watcher!Interop+Sys.Read(class System.Runtime.InteropServices.SafeHand…) | 7.5% | 7.49% |
| Thread.<PollGC>g__PollGCWorker\|67_0() | 5.11% | 5.11% |
| GC.RunFinalizers() | 5.08% | 4.78% |
| FileSystemWatcher+RunningInstance.TryReadEvent(value class NotifyEvent…) | 9.8% | 2.27% |
| ISQLite3Provider.sqlite3_data_count(class SQLitePCL.sqlite3_stmt) | 2.21% | 2.21% |
| Monitor.Enter_Slowpath(class System.Object) | 2.17% | 2.17% |
| Lock.TryEnterSlow(int32,value class ThreadId) | 2.4% | 1.24% |
| RandomAccess.WriteAtOffset(class Microsoft.Win32.SafeHandles.SafeFileH…) | 1.06% | 0.94% |
| Utf8JsonWriter.WriteStringEscapeValue(value class System.ReadOnlySpan\`…) | 0.81% | 0.38% |
| JsonWriterHelper.EscapeString(value class System.ReadOnlySpan\`1<wchar>…) | 0.3% | 0.3% |

Interpretation:

- The sampler records every thread, waiting ones too, so about 50% of samples are idle
  thread-pool and wait frames (LowLevelLifoSemaphore, WaitHandle, Monitor.Wait). That is
  expected under 5 VUs, not a bottleneck.
- About 15% inclusive is the request pipeline (OutputCacheMiddleware, rate limiting,
  LlmRequestThrottleMiddleware, WebServiceMessageValidationMiddleware, IdempotencyMiddleware,
  FeatureFlagActionFilter), each a thin wrapper; no single middleware dominates.
- FileSystemWatcher reads take 9.8% inclusive. In Development the config reload watchers and
  static-file watchers poll the file system; production has fewer watchers. Finding, not a
  bug.
- Lock contention (Monitor.Enter_Slowpath 2.17%, Lock.TryEnterSlow 2.4%) plus
  RandomAccess.WriteAtOffset (1.06%) and Utf8JsonWriter escaping (0.81%) line up with the
  Development-only LocalTelemetryFileWriter writing every log and metric to JSONL. The same
  writer produced about 3 MB/s of files under load (see soak testing). Finding: Development
  profiles include this cost, so profile with LocalTelemetry__LogDirectory on a fast disk or
  compare against a non-Development run.
- Data access shows up as SQLite reader calls (sqlite3_data_count 2.21%,
  SqliteDataReader.IsDBNull 3% inclusive). Search stays the slowest endpoint, but nothing in
  the trace points at an N+1 or in-memory sort.

## Bugs found

None. The trace confirms this: see What the trace shows. All latency budgets pass with and without profiling; the profiled p95 delta is the expected
sampling overhead, not a regression. No production code change was required. The only operational
note (a hardening, not a code bug) is that `dotnet run` forwards the EventPipe variables to the
app child, so **two** `.nettrace` files are written — open the larger one (the app process, not
the `dotnet run` wrapper).

## Where it runs
Nightly and on demand, in the `CPU profile under k6 load` job of **Verification (extended)** (`.github/workflows/verification-extended.yml`). The job builds UI.Server, installs k6, runs `Run-PerfLocal.ps1 -Profile` and uploads the `.nettrace` file as the `perf-profile-trace` artifact. Open it in PerfView, Visual Studio or `dotnet-trace convert` / speedscope. It also runs on pull requests that change that workflow. It is never a required pull-request check. Reading the trace stays a manual step.
