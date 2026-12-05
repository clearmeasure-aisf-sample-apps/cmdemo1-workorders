#!/usr/bin/env pwsh
# OWASP ZAP baseline scan (spider + passive scan only) against a LOCALLY running app.
# Refuses any target that is not http://127.0.0.1 or http://localhost.
[CmdletBinding()]
param(
    [string]$ZapHome = '',
    [string]$JavaHome = '',
    [ValidateSet('Low', 'Medium', 'High')]
    [string]$FailOn = 'High',
    [string]$Target = 'http://127.0.0.1:5090'
)

$ErrorActionPreference = 'Stop'

# --- Local-only guard ------------------------------------------------------
$hostName = [System.Uri]::new($Target).Host
if ($hostName -ne '127.0.0.1' -and $hostName -ne 'localhost' -and $hostName -ne '::1') {
    throw "Refusing non-local target '$Target'. Only http://127.0.0.1 or http://localhost is allowed."
}

if ([string]::IsNullOrWhiteSpace($ZapHome)) {
    $ZapHome = if ($env:ZAP_HOME) { $env:ZAP_HOME } else { 'zap.sh' }
}
$zapSh = if (Test-Path (Join-Path $ZapHome 'zap.sh')) { Join-Path $ZapHome 'zap.sh' } else { $ZapHome }
$planPath = Join-Path $PSScriptRoot 'zap-baseline-plan.yaml'
$repoRoot = Split-Path -Parent (Split-Path -Parent $PSScriptRoot)

# Fresh temp dir per run: server DB + ZAP home + reports live outside the repo.
$runDir = New-Item -ItemType Directory -Path (Join-Path ([System.IO.Path]::GetTempPath()) "zap-baseline-$(Get-Random)") -Force
$reportDir = Join-Path $runDir.FullName 'reports'
New-Item -ItemType Directory -Path $reportDir -Force | Out-Null
$zapHome = Join-Path $runDir.FullName 'zap-home'
$serverLog = Join-Path $runDir.FullName 'server.log'

# --- Start the server --------------------------------------------------------
$serverArgs = 'run --no-build -c Release --no-launch-profile --project ' +
    (Join-Path $repoRoot 'src/UI/Server') + " --urls=$Target"
$startInfo = [System.Diagnostics.ProcessStartInfo]::new('dotnet', $serverArgs)
$startInfo.WorkingDirectory = $repoRoot
$startInfo.UseShellExecute = $false
$startInfo.RedirectStandardOutput = $true
$startInfo.RedirectStandardError = $true
$startInfo.Environment['ASPNETCORE_ENVIRONMENT'] = 'Development'
$startInfo.Environment['ConnectionStrings__SqlConnectionString'] = "Data Source=$(Join-Path $runDir.FullName 'zap.db')"
$startInfo.Environment['ApiKeyAuthentication__Enabled'] = 'false'
$startInfo.Environment['DISABLE_AUTO_CANCEL_AGENT'] = 'true'
$server = [System.Diagnostics.Process]::Start($startInfo)

function Stop-Server {
    if ($server -and -not $server.HasExited) {
        # Kill the dotnet process tree (dotnet run spawns the app as a child).
        try {
            $server.Kill($true) | Out-Null
            $server.WaitForExit(10000) | Out-Null
        } catch {
            Write-Warning "Could not stop server process $($server.Id): $_"
        }
    }
    if ($server) { $server.Dispose(); $script:server = $null }
}

Write-Host "Server starting (PID $($server.Id)) ..."
try {
    # Wait for /_healthcheck: 200 (Healthy) or 503 (Degraded) both mean "up enough to scan".
    $up = $false
    $deadline = [DateTime]::UtcNow.AddSeconds(120)
    while ([DateTime]::UtcNow -lt $deadline -and -not $up) {
        if ($server.HasExited) { break }
        try {
            $response = [System.Net.HttpWebRequest]::Create("$Target/_healthcheck")
            $response.Timeout = 2000
            $response.Method = 'GET'
            $up = (([int]$response.GetResponse().StatusCode) -in @(200, 503))
        } catch [System.Net.WebException] {
            $status = [int]$_.Exception.Response.StatusCode
            if ($status -eq 503) { $up = $true }
        }
        if (-not $up) { Start-Sleep -Seconds 2 }
    }
    if (-not $up) { throw "Server did not become ready at $Target/_healthcheck within 120s." }
    Write-Host "Server is up. Running ZAP baseline scan ..."

    # --- Run ZAP ------------------------------------------------------------------
    # Pre-substitute ${TARGET}/${REPORT_DIR} so ZAP sees concrete urls (robust).
    $concretePlan = Join-Path $runDir.FullName 'plan-substituted.yaml'
    (Get-Content -Raw $planPath).Replace('${TARGET}', $Target).Replace('${REPORT_DIR}', $reportDir) | Set-Content -Path $concretePlan -NoNewline
    $zapArgs = @('-cmd', '-autorun', $concretePlan, '-dir', $zapHome)
    $zapStart = [System.Diagnostics.ProcessStartInfo]::new($zapSh, ($zapArgs -join ' '))
    $zapStart.WorkingDirectory = $runDir.FullName
    $zapStart.UseShellExecute = $false
    $zapStart.RedirectStandardOutput = $true
    $zapStart.RedirectStandardError = $true
    $zapStart.Environment['TARGET'] = $Target
    $zapStart.Environment['REPORT_DIR'] = $reportDir
    if ($JavaHome) { $zapStart.Environment['JAVA_HOME'] = $JavaHome }
    $zapProcess = [System.Diagnostics.Process]::Start($zapStart)
    $zapStdout = $zapProcess.StandardOutput.ReadToEnd()
    $zapStderr = $zapProcess.StandardError.ReadToEnd()
    $zapProcess.WaitForExit()
    Add-Content -Path $serverLog -Value $zapStdout
    if ($zapProcess.ExitCode -ne 0) {
        Write-Warning "ZAP exited with code $($zapProcess.ExitCode). Stderr tail: $($zapStderr)"
    }

    # --- Summarize the JSON report ---------------------------------------------------
    $jsonReport = Join-Path $reportDir 'zap-baseline.json'
    if (-not (Test-Path $jsonReport)) { throw "ZAP report not found at $jsonReport" }
    $report = Get-Content -Raw $jsonReport | ConvertFrom-Json
    $alerts = @($report.site | ForEach-Object { $_.alerts } | Where-Object { $_ })
    $riskNames = @{ 0 = 'Informational'; 1 = 'Low'; 2 = 'Medium'; 3 = 'High' }
    $failCode = @{ 'Low' = 1; 'Medium' = 2; 'High' = 3 }[$FailOn]
    $acceptedPath = Join-Path $PSScriptRoot 'accepted-alerts.json'
    $acceptedPluginIds = @()
    if (Test-Path $acceptedPath) {
        $acceptedPluginIds = @(Get-Content -Raw $acceptedPath | ConvertFrom-Json | ForEach-Object { [string]$_.pluginId })
    }
    Write-Host "`n=== ZAP baseline scan: $Target ==="
    foreach ($code in @(3, 2, 1, 0)) {
        $count = @($alerts | Where-Object { [int]$_.riskcode -eq $code }).Count
        Write-Host ("{0,-16}: {1}" -f $riskNames[$code], $count)
    }
    $failing = @($alerts | Where-Object { [int]$_.riskcode -ge $failCode -and [string]$_.pluginid -notin $acceptedPluginIds })
    foreach ($alert in $alerts) {
        Write-Host ("[{0}] plugin {1}: {2} ({3} instance(s))" -f $riskNames[[int]$alert.riskcode], $alert.pluginid, $alert.name, $alert.count)
    }
    foreach ($alert in $failing) {
        Write-Host ("FAIL> [{0}] plugin {1}: {2} @ {3}" -f $riskNames[[int]$alert.riskcode], $alert.pluginid, $alert.name, (@($alert.instances)[0].uri))
    }

    # Copy results into the repo results dir for inspection.
    New-Item -ItemType Directory -Path (Join-Path $PSScriptRoot 'results') -Force | Out-Null
    $gitignorePath = Join-Path $PSScriptRoot 'results/.gitignore'
    if (-not (Test-Path $gitignorePath)) {
        Set-Content -Path $gitignorePath -Value @('*', '!.gitignore')
    }
    Copy-Item -Path $jsonReport -Destination (Join-Path $PSScriptRoot 'results/zap-baseline-latest.json') -Force
    Copy-Item -Path (Join-Path $reportDir 'zap-baseline.md') -Destination (Join-Path $PSScriptRoot 'results/zap-baseline-latest.md') -Force -ErrorAction SilentlyContinue
    Write-Host "`nReports: $reportDir and scripts/zap/results/"
    Write-Host "Run dir (server log, ZAP home): $($runDir.FullName)"

    if ($failing.Count -gt 0) {
        Write-Host ("RESULT: FAIL ({0} alert(s) at or above {1}, excluding accepted)" -f $failing.Count, $FailOn)
        exit 1
    }
    Write-Host "RESULT: PASS (no alerts at or above $FailOn, excluding accepted)"
    exit 0
}
finally {
    Stop-Server
}
