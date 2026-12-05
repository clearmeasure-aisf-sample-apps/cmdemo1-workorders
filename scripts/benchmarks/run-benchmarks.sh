#!/usr/bin/env bash
# Runs the BenchmarkDotNet hot-path benchmarks from the repository root and exports JSON artifacts
# for the baseline comparison (scripts/benchmarks/compare-baseline.py).
set -euo pipefail
cd "$(git rev-parse --show-toplevel 2>/dev/null || pwd)"
dotnet run -c Release --project src/Benchmarks -- \
  --filter '*' --exporters json --artifacts BenchmarkDotNet.Artifacts "$@"
