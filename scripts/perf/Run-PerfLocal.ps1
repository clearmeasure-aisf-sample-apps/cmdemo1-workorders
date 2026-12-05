#!/usr/bin/env pwsh
# Runs a k6 scenario against a locally started UI.Server on SQLite, mirroring how
# src/AcceptanceTests/ServerFixture.cs starts the server: dotnet run --no-build in Release,
# ASPNETCORE_ENVIRONMENT=Development, a SQLite "Data Source=" connection string (the server
# creates and migrates the schema itself via TestingDatabaseStartupFilter), API key auth off,
# auto-cancel agent off. Data is seeded through the /api/test-support surface so the query
# endpoints run against real rows.
#
# -Profile: capture a CPU sampling trace (EventPipe) of the server only, via runtime
# environment variables (no dotnet-trace install needed). The trace is written to
# k6/results/trace-{pid}.nettrace.
#
# Prerequisite: the solution is already built in Release (dotnet build src/ChurchBulletin.sln -c Release).
# This script builds nothing.
#
# Usage:
#   pwsh scripts/perf/Run-PerfLocal.ps1                       (default: api-latency.js)
#   pwsh scripts/perf/Run-PerfLocal.ps1 -Script load-ramp.js
#   pwsh scripts/perf/Run-PerfLocal.ps1 -Profile              (EventPipe CPU trace of the server)
#   pwsh scripts/perf/Run-PerfLocal.ps1 -Script soak.js -Duration 30m
#   -Duration is passed through to the k6 run as the DURATION env var.
# Exit code: k6's exit code (0 when every threshold passes).
param(
    [string]$Script = 'api-latency.js',
    [switch]$Profile,
    [string]$Duration
)

$ErrorActionPreference = 'Stop'

function Wait-ForHealth([string]$Url, [int]$TimeoutSeconds) {
    $deadline = (Get-Date).AddSeconds($TimeoutSeconds)
    while ((Get-Date) -lt $deadline) {
        try {
            $response = Invoke-WebRequest -Uri "$Url/_healthcheck" -SkipHttpErrorCheck -TimeoutSec 5
            if ($response.StatusCode -eq 200 -or $response.StatusCode -eq 503) {
                Write-Host "Health: $Url/_healthcheck -> $($response.StatusCode)"
                return
            }
        }
        catch {
            # Server not up yet; keep waiting.
        }
        Start-Sleep -Milliseconds 1000
    }
    throw "UI.Server did not become healthy at $Url/_healthcheck within $TimeoutSeconds seconds."
}

function Seed-Data([string]$Url, [string]$Secret, [int]$Employees, [int]$WorkOrders) {
    $headers = @{ 'X-Test-Support-Secret' = $Secret }
    $userNames = @()
    for ($i = 1; $i -le $Employees; $i++) {
        $body = @{ testTag = "perf$i" } | ConvertTo-Json
        $response = Invoke-RestMethod -Uri "$Url/api/test-support/employees" -Method Post -Headers $headers -ContentType 'application/json' -Body $body
        $userNames += $response.userName
    }
    for ($i = 1; $i -le $WorkOrders; $i++) {
        $body = @{
            testTag         = "perf$i"
            creatorUserName = $userNames[$i % $userNames.Count]
            title           = "Perf work order $i"
        } | ConvertTo-Json
        Invoke-RestMethod -Uri "$Url/api/test-support/work-orders" -Method Post -Headers $headers -ContentType 'application/json' -Body $body | Out-Null
    }
    Write-Host "Seeded $Employees employees and $WorkOrders work orders via /api/test-support."
}

$RepoRoot = Split-Path -Parent (Split-Path -Parent $PSScriptRoot)
$K6 = if ($env:K6) { $env:K6 } else { 'k6' }  # set K6 to the k6 binary path when k6 is not on PATH
$ResultsDir = Join-Path $PSScriptRoot 'k6/results'
$DbPath = Join-Path $ResultsDir 'perf.db'
# Port is overridable via PERF_BASE_URL so concurrent local runs (e.g. several agent worktrees)
# do not collide; the default matches the historical 5080.
$BaseUrl = if ($env:PERF_BASE_URL) { $env:PERF_BASE_URL } else { 'http://127.0.0.1:5080' }
$TestSupportSecret = [guid]::NewGuid().ToString('N')  # throwaway per run; local server only
$EmployeeCount = 25
$WorkOrderCount = 250
$HealthTimeoutSeconds = 180
$TracePath = $null

New-Item -ItemType Directory -Force -Path $ResultsDir | Out-Null
Remove-Item -Force $DbPath -ErrorAction SilentlyContinue
$ServerStdoutLog = Join-Path $ResultsDir 'server-stdout.log'
$ServerStderrLog = Join-Path $ResultsDir 'server-stderr.log'
Remove-Item -Force $ServerStdoutLog, $ServerStderrLog -ErrorAction SilentlyContinue

# Server environment (mirrors ServerFixture.ConfigureServerEnvironment + ApplySqliteServerEnvironment).
# Development appsettings disable the API rate limiter (ApiRateLimiting:Enabled=false), so the
# 5-VU scenario does not trip the 100 permits/60s production limit.
$env:ASPNETCORE_ENVIRONMENT = 'Development'
$env:ConnectionStrings__SqlConnectionString = "Data Source=$DbPath"
$env:ApiKeyAuthentication__Enabled = 'false'
$env:DISABLE_AUTO_CANCEL_AGENT = 'true'
# Keep the Development JSONL telemetry out of the repo bin folder; under load it grows by GBs.
$TelemetryDir = Join-Path ([System.IO.Path]::GetTempPath()) 'perf-local-telemetry'
Remove-Item -Recurse -Force $TelemetryDir -ErrorAction SilentlyContinue
$env:LocalTelemetry__LogDirectory = $TelemetryDir
$env:TestSupport__Enabled = 'true'
$env:TestSupport__Secret = $TestSupportSecret
$env:BASE_URL = $BaseUrl

# EventPipe capture for -Profile. `dotnet run` spawns the app as a child process, so the
# environment variables are inherited by the actual server process; {pid} is expanded by
# the runtime to the process that writes the trace (the app, not the dotnet-run wrapper).
if ($Profile) {
    $TracePath = Join-Path $ResultsDir 'trace-{pid}.nettrace'
    $env:DOTNET_EnableEventPipe = '1'
    $env:DOTNET_EventPipeOutputPath = $TracePath
    $env:DOTNET_EventPipeConfig = 'Microsoft-DotNETCore-SampleProfiler:0:5,Microsoft-Windows-DotNETRuntime:0x1:4'
    $env:DOTNET_EventPipeOutputStreaming = '1'
    Write-Host "Profiling ON: EventPipe CPU sampling + GC events -> $TracePath (inherited by the server child process)"
}

$server = Start-Process -FilePath 'dotnet' `
    -ArgumentList "run --no-build -c Release --no-launch-profile --urls=$BaseUrl" `
    -WorkingDirectory (Join-Path $RepoRoot 'src/UI/Server') `
    -RedirectStandardOutput $ServerStdoutLog `
    -RedirectStandardError $ServerStderrLog `
    -PassThru -NoNewWindow
Write-Host "UI.Server started (dotnet run pid $($server.Id)) at $BaseUrl, SQLite: $DbPath; logs: $ResultsDir; telemetry: $TelemetryDir"

$k6Exit = 1
try {
    Wait-ForHealth $BaseUrl $HealthTimeoutSeconds
    Seed-Data $BaseUrl $TestSupportSecret $EmployeeCount $WorkOrderCount
    Push-Location $RepoRoot
    try {
        if ($Duration) {
            $env:DURATION = $Duration
        }
        & $K6 run (Join-Path $PSScriptRoot ('k6/' + $Script))
        $k6Exit = $LASTEXITCODE
    }
    finally {
        Pop-Location
    }
}
finally {
    # Kill by the PID we started (plus its child: `dotnet run` spawns the app).
    if (-not $server.HasExited) {
        try { & pkill -P $server.Id 2>$null | Out-Null } catch {}
        $server.Kill() | Out-Null
    }
    try { $server.WaitForExit(15000) | Out-Null } catch {}
    Write-Host "UI.Server stopped (pid $($server.Id))."
    $telemetryMb = [math]::Round(((Get-ChildItem -Recurse -File $TelemetryDir -ErrorAction SilentlyContinue | Measure-Object Length -Sum).Sum) / 1MB, 1)
    Write-Host "Local telemetry written during the run: $telemetryMb MB in $TelemetryDir (delete it when done)."
    if ($Profile) {
        $traces = Get-ChildItem -Path $ResultsDir -Filter 'trace-*.nettrace' -ErrorAction SilentlyContinue
        foreach ($trace in $traces) {
            Write-Host "Trace: $($trace.FullName) ($([math]::Round($trace.Length / 1KB, 1)) KB)"
        }
    }
}
exit $k6Exit
