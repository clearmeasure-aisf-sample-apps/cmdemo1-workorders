#!/usr/bin/env pwsh
# Shadow-traffic verification: starts TWO UI.Server instances on SQLite — a PRIMARY on
# http://127.0.0.1:5111 and a SHADOW on http://127.0.0.1:5112 — seeds both with the same
# data, then runs scripts/shadow/k6/shadow.js, which mirrors every request from primary to
# shadow and measures the shadow's health (errors, status mismatches, latency). The primary
# is the only response used; the shadow's response is discarded.
#
# The primary is always this repo's src/UI/Server. The shadow defaults to the same project
# (a self-shadow sanity run) but -ShadowProject can point at a different worktree's
# src/UI/Server to shadow a PR build — that worktree must already be built in Release
# (dotnet build src/ChurchBulletin.sln -c Release there); this script builds nothing.
#
# Mirrors how scripts/perf/Run-PerfLocal.ps1 starts the server: dotnet run --no-build in
# Release, ASPNETCORE_ENVIRONMENT=Development, a SQLite "Data Source=" connection string
# (the server creates and migrates the schema itself via TestingDatabaseStartupFilter),
# API key auth off, auto-cancel agent off, each instance with its own temp directory for
# the database and LocalTelemetry__LogDirectory. Data is seeded through the /api/test-support
# surface so the query endpoints run against real rows.
#
# Usage: pwsh scripts/shadow/Start-ShadowPair.ps1 [-ShadowProject <path/to/another/worktree/src/UI/Server>]
# Exit code: k6's exit code (0 when every threshold passes).
param(
    [string]$ShadowProject = ''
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
        $body = @{ testTag = "shadow$i" } | ConvertTo-Json
        $response = Invoke-RestMethod -Uri "$Url/api/test-support/employees" -Method Post -Headers $headers -ContentType 'application/json' -Body $body
        $userNames += $response.userName
    }
    for ($i = 1; $i -le $WorkOrders; $i++) {
        $body = @{
            testTag         = "shadow$i"
            creatorUserName = $userNames[$i % $userNames.Count]
            title           = "Shadow work order $i"
        } | ConvertTo-Json
        Invoke-RestMethod -Uri "$Url/api/test-support/work-orders" -Method Post -Headers $headers -ContentType 'application/json' -Body $body | Out-Null
    }
    Write-Host "Seeded $Employees employees and $WorkOrders work orders at $Url via /api/test-support."
}

# Starts one UI.Server from $ProjectPath at $BaseUrl. Each instance gets its own temp
# directory holding the SQLite database and LocalTelemetry__LogDirectory so the two
# instances never share state. Connection-string env vars are set right before the spawn
# because Start-Process captures the ambient environment at spawn time.
function Start-ServerInstance([string]$Name, [string]$BaseUrl, [string]$ProjectPath, [string]$TempBase) {
    $InstanceDir = Join-Path $TempBase $Name
    New-Item -ItemType Directory -Force -Path (Join-Path $InstanceDir 'telemetry') | Out-Null
    $DbPath = Join-Path $InstanceDir "$Name.db"
    Remove-Item -Force $DbPath -ErrorAction SilentlyContinue
    $env:ConnectionStrings__SqlConnectionString = "Data Source=$DbPath"
    $env:LocalTelemetry__LogDirectory = Join-Path $InstanceDir 'telemetry'
    $ResultsDir = Join-Path $PSScriptRoot 'k6/results'
    $server = Start-Process -FilePath 'dotnet' `
        -ArgumentList "run --no-build -c Release --no-launch-profile --urls=$BaseUrl" `
        -WorkingDirectory $ProjectPath `
        -RedirectStandardOutput (Join-Path $ResultsDir "$Name-stdout.log") `
        -RedirectStandardError (Join-Path $ResultsDir "$Name-stderr.log") `
        -PassThru -NoNewWindow
    Write-Host "$Name UI.Server started (dotnet run pid $($server.Id)) at $BaseUrl, SQLite: $DbPath"
    return $server
}

# Kills the dotnet run process plus its spawned child app, like Run-PerfLocal.ps1.
function Stop-ServerInstance([string]$Name, [System.Diagnostics.Process]$Server) {
    if (-not $Server.HasExited) {
        try { & pkill -P $Server.Id 2>$null | Out-Null } catch {}
        $Server.Kill() | Out-Null
    }
    try { $Server.WaitForExit(15000) | Out-Null } catch {}
    Write-Host "$Name UI.Server stopped (pid $($Server.Id))."
}

$RepoRoot = Split-Path -Parent (Split-Path -Parent $PSScriptRoot)
$K6 = if ($env:K6) { $env:K6 } else { 'k6' }  # set K6 to the k6 binary path when k6 is not on PATH
$PrimaryProject = Join-Path $RepoRoot 'src/UI/Server'
if ($ShadowProject -eq '') {
    $ShadowProject = $PrimaryProject  # self-shadow sanity run by default
}
if (-not [System.IO.Path]::IsPathRooted($ShadowProject)) {
    $ShadowProject = Join-Path $RepoRoot $ShadowProject
}
$PrimaryUrl = 'http://127.0.0.1:5111'
$ShadowUrl = 'http://127.0.0.1:5112'
$TestSupportSecret = [guid]::NewGuid().ToString('N')  # throwaway per run; local servers only
$EmployeeCount = 25
$WorkOrderCount = 250
$HealthTimeoutSeconds = 180
$TempBase = Join-Path ([System.IO.Path]::GetTempPath()) ("shadow-" + [guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Force -Path $TempBase | Out-Null
New-Item -ItemType Directory -Force -Path (Join-Path $PSScriptRoot 'k6/results') | Out-Null

# Server environment (mirrors ServerFixture.ConfigureServerEnvironment + ApplySqliteServerEnvironment
# in scripts/perf/Run-PerfLocal.ps1). Development appsettings disable the API rate limiter
# (ApiRateLimiting:Enabled=false), so the mirrored load does not trip the 100 permits/60s
# production limit.
$env:ASPNETCORE_ENVIRONMENT = 'Development'
$env:ApiKeyAuthentication__Enabled = 'false'
$env:DISABLE_AUTO_CANCEL_AGENT = 'true'
$env:TestSupport__Enabled = 'true'
$env:TestSupport__Secret = $TestSupportSecret

$primary = Start-ServerInstance 'primary' $PrimaryUrl $PrimaryProject $TempBase
$shadow = Start-ServerInstance 'shadow' $ShadowUrl $ShadowProject $TempBase

$k6Exit = 1
try {
    Wait-ForHealth $PrimaryUrl $HealthTimeoutSeconds
    Wait-ForHealth $ShadowUrl $HealthTimeoutSeconds
    Seed-Data $PrimaryUrl $TestSupportSecret $EmployeeCount $WorkOrderCount
    Seed-Data $ShadowUrl $TestSupportSecret $EmployeeCount $WorkOrderCount
    Push-Location $RepoRoot
    try {
        if (-not $env:PRIMARY_URL) { $env:PRIMARY_URL = $PrimaryUrl }
        if (-not $env:SHADOW_URL) { $env:SHADOW_URL = $ShadowUrl }
        & $K6 run (Join-Path $PSScriptRoot 'k6/shadow.js')
        $k6Exit = $LASTEXITCODE
    }
    finally {
        Pop-Location
    }
}
finally {
    Stop-ServerInstance 'primary' $primary
    Stop-ServerInstance 'shadow' $shadow
    Remove-Item -Recurse -Force $TempBase -ErrorAction SilentlyContinue
}
exit $k6Exit
