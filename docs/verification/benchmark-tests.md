# Benchmark tests for hot code paths

This suite benchmarks the hot in-process code paths that the Work Order app runs on every request
and on every save: the `IQueryable` filters the search handlers share, the JSON serialization of the
`WebServiceMessage` envelope, and the state-command resolution for a work order. It verifies that those
paths stay fast, and that a regression above a 20 percent threshold is caught.

## What it verifies

- **Work-order filtering** — the in-memory `IQueryable` predicates from `WorkOrderQueryFilters`
  (by status; by assignee and status; overdue-only) over a deterministic work-order list.
- **Serialization** — building and serializing a `WebServiceMessage` envelope around a work-order array,
  and a full round trip back through `System.Text.Json` into the envelope and its body object.
- **State-command resolution** — `StateCommandList.GetValidStateCommands` for a draft work order owned by
  the current user, and `WorkOrderStatus.FromCode`.

All data is deterministic (`Random` seed 42), so the numbers are comparable run to run.

## Scenarios

`src/Benchmarks` (assembly `ClearMeasure.Bootcamp.Benchmarks`, project in the `Tests` solution folder):

- `WorkOrderFilterBenchmarks` — `[Params(1000, 10000)]`, `[MemoryDiagnoser]`; `FilterByStatus`,
  `FilterByAssigneeAndStatus`, `FilterOverdueOnly`.
- `WorkOrderSerializationBenchmarks` — `[Params(100, 10000)]`, `[MemoryDiagnoser]`; `SerializeEnvelope`,
  `RoundTrip`.
- `StateCommandBenchmarks` — `[MemoryDiagnoser]`; `GetValidCommands`, `FromCode`.

## How to run

Quick dry run (fast, no real measurement):

```sh
dotnet run -c Release --project src/Benchmarks -- --filter '*' --job dry
```

Full run with the JSON exporter (what the gate script consumes):

```sh
./scripts/benchmarks/run-benchmarks.sh
# or: pwsh ./scripts/benchmarks/run-benchmarks.ps1
```

The exporter writes `BenchmarkDotNet.Artifacts/results/*-report-full-compressed.json`.

## How the 20 percent gate works

`scripts/benchmarks/compare-baseline.py` compares the current run against the stored baseline:

```sh
python3 scripts/benchmarks/compare-baseline.py \
  --baseline docs/verification/benchmark-baseline.json \
  --results-dir BenchmarkDotNet.Artifacts/results \
  --threshold 0.20
```

It reads every `*-report-full-compressed.json`, builds a `{FullName: Mean (ns)}` map, and compares it
to the baseline map `{FullName: Mean}`. It prints a table of baseline, current, and percent change, and
exits **1** if any current `Mean` exceeds `baseline * (1 + threshold)` (a 20% regression). Benchmarks
present in the current run but missing from the baseline are reported as `NEW`, not failures; benchmarks
in the baseline but absent from the current run are reported as `MISSING`.

## How to update the baseline

Run the full benchmark, then write the current results as the new baseline:

```sh
python3 scripts/benchmarks/compare-baseline.py \
  --baseline docs/verification/benchmark-baseline.json \
  --results-dir BenchmarkDotNet.Artifacts/results \
  --threshold 0.20 \
  --write-baseline
```

This writes the current `{FullName: Mean}` map (sorted keys, indent 2) to
`docs/verification/benchmark-baseline.json`.

## Results

### Results (Linux box, 8 cores, .NET 10, --job short)

| Method           | Mean       | Error     | StdDev    | Gen0   | Allocated |
|----------------- |-----------:|----------:|----------:|-------:|----------:|
| GetValidCommands | 446.452 ns | 85.888 ns | 4.7078 ns | 0.0124 |    1056 B |
| FromCode         |   8.626 ns |  7.783 ns | 0.4266 ns |      - |         - |
| Method                    | Count | Mean       | Error      | StdDev    | Allocated |
|-------------------------- |------ |-----------:|-----------:|----------:|----------:|
| FilterByStatus            | 1000  |   901.7 us | 3,739.6 us | 204.98 us |  13.44 KB |
| FilterByAssigneeAndStatus | 1000  | 1,887.5 us | 6,672.6 us | 365.75 us |  21.94 KB |
| FilterOverdueOnly         | 1000  | 1,280.6 us | 1,037.5 us |  56.87 us |  17.96 KB |
| FilterByStatus            | 10000 |   862.5 us |   504.6 us |  27.66 us |  13.57 KB |
| FilterByAssigneeAndStatus | 10000 | 1,358.2 us |   299.4 us |  16.41 us |  21.89 KB |
| FilterOverdueOnly         | 10000 | 1,741.0 us | 4,074.7 us | 223.35 us |  17.96 KB |
| Method            | Count | Mean         | Error        | StdDev       | Gen0     | Gen1     | Gen2     | Allocated   |
|------------------ |------ |-------------:|-------------:|-------------:|---------:|---------:|---------:|------------:|
| SerializeEnvelope | 100   |     492.7 us |     582.6 us |     31.93 us | 138.6719 | 138.6719 | 138.6719 |    557.2 KB |
| EnvelopeRoundTrip | 100   |   1,270.8 us |   2,864.4 us |    157.01 us | 195.3125 | 195.3125 | 195.3125 |   920.49 KB |
| SerializeEnvelope | 10000 |  92,167.4 us | 288,731.6 us | 15,826.35 us |        - |        - |        - | 55296.98 KB |
| EnvelopeRoundTrip | 10000 | 162,111.2 us |  46,362.1 us |  2,541.27 us |        - |        - |        - | 91900.51 KB |

- Baseline stored in docs/verification/benchmark-baseline.json from this run; compare-baseline.py against it reports all 12 benchmarks OK (0.0%).
- The in-memory WorkOrderQueryFilters benchmarks cost about 1 ms whether the list has 1,000 or 10,000 work orders: the time is dominated by compiling the LINQ expression tree on each call (EnumerableQuery), not by scanning. In production the same filters are translated by EF Core to SQL, so this benchmark guards the filter-building code, not database time.
- One WebServiceMessage envelope of 100 work orders allocates about 0.55 MB and 10,000 work orders about 55 MB (round trip about 92 MB, 160 ms): the body is serialized JSON stored as a string inside a second JSON document, so it is escaped twice. A large search result is the main payload cost; a follow-up could page results or send the body as raw JSON.
- No production bug was found by this technique.

## Where it runs
- **Nightly and on demand:** the `Benchmarks` job of **Verification (extended)** (`.github/workflows/verification-extended.yml`) runs `run-benchmarks.sh --job short`, then `compare-baseline.py`. It uploads the results as the `benchmark-results` artifact. The stored baseline was measured on different hardware than a hosted runner, so a regression there is reported as a **warning**. For a hard gate, run the same compare on the baseline machine.
- It is never a required pull-request check.
