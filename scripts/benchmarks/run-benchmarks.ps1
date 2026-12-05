# Runs the BenchmarkDotNet hot-path benchmarks from the repository root and exports JSON artifacts
# for the baseline comparison (scripts/benchmarks/compare-baseline.py).
Set-StrictMode -Language 2
$ErrorActionPreference = 'Stop'
Set-Location (Join-Path $PSScriptRoot '..', '..')
dotnet run -c Release --project src/Benchmarks -- --filter '*' --exporters json --artifacts BenchmarkDotNet.Artifacts $args
