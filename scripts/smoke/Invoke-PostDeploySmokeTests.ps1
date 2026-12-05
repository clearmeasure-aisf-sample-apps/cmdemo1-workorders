#!/usr/bin/env pwsh
# Post-deploy smoke test: polls the live app's endpoints until they pass
# or the deadline (TimeoutSeconds) is reached.
# Never prints response headers. Exit 0 when every check passes, 1 otherwise.

param(
    [Parameter(Mandatory)]
    [string]$BaseUrl,

    [string]$ChecksFile = (Join-Path $PSScriptRoot 'smoke-checks.json'),

    [int]$TimeoutSeconds = 300,

    [int]$RetryDelaySeconds = 10
)

Set-StrictMode -Version Latest

# Small helper: read an optional PSObject property without StrictMode throw.
function Get-Field($obj, $name) {
    if ($null -eq $obj) { return $null }
    $prop = $obj.PSObject.Properties[$name]
    if ($prop) { return $prop.Value }
    return $null
}

$deadline = (Get-Date).AddSeconds($TimeoutSeconds)
$checks = Get-Content -Raw -LiteralPath $ChecksFile | ConvertFrom-Json

$allPassed = $true
foreach ($check in $checks) {
    $passed = $false
    $lastStatus = $null
    $deadline = (Get-Date).AddSeconds($TimeoutSeconds)
    while ((Get-Date) -lt $deadline) {
        try {
            $response = Invoke-WebRequest -Uri (($BaseUrl.TrimEnd('/')) + $check.path) `
                -SkipHttpErrorCheck -UseBasicParsing -TimeoutSec 30
        } catch {
            $response = $null
        }
        if ($response) { $lastStatus = $response.StatusCode }
        if ($response -and ($response.StatusCode -eq $check.expectStatus)) {
            # Invoke-WebRequest returns Content as [byte[]] when the content type is
            # not text; coerce to a UTF-8 string so comparisons and JSON parsing work.
            $content = $response.Content
            if ($content -is [byte[]]) { $content = [System.Text.Encoding]::UTF8.GetString($content) }
            $ok = $true
            $expectFirstLine = Get-Field $check 'expectFirstLine'
            if ($expectFirstLine) {
                $ok = ($content -split "`r?`n")[0] -ceq $expectFirstLine
            }
            $expectBodyContains = Get-Field $check 'expectBodyContains'
            if ($ok -and $expectBodyContains) {
                $ok = $content.Contains($expectBodyContains)
            }
            $expectJsonProperty = Get-Field $check 'expectJsonProperty'
            if ($ok -and $expectJsonProperty) {
                $ok = $false
                try {
                    $json = $content | ConvertFrom-Json
                    $value = Get-Field $json $expectJsonProperty
                    $ok = $null -ne $value -and $value -ne ''
                } catch {
                    $ok = $false
                }
            }
            if ($ok) { $passed = $true; break }
        }
        if ((Get-Date) -ge $deadline) { break }
        Start-Sleep -Seconds $RetryDelaySeconds
    }
    if ($passed) {
        Write-Host "PASS $($check.name)"
    } else {
        $allPassed = $false
        $status = $null
        if ($lastStatus) { $status = " (last status $lastStatus)" }
        Write-Host "FAIL $($check.name): did not pass before timeout${status}"
    }
}

exit $(if ($allPassed) { 0 } else { 1 })
