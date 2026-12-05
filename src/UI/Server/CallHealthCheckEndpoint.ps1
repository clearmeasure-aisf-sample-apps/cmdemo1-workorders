param(
    [string]$server
)

Write-Host "Provided server url: $server"

$smoke = Join-Path $PSScriptRoot 'Invoke-PostDeploySmokeTests.ps1'
if (Test-Path $smoke) {
    & $smoke -BaseUrl $server
    exit $LASTEXITCODE
}

$uri = "$server/_healthcheck"
Write-Host "Smoke testing $uri"
$deadline = (Get-Date).AddSeconds(300)
$passed = $false
while ((Get-Date) -lt $deadline) {
    try {
        $response = Invoke-WebRequest -Uri $uri -SkipHttpErrorCheck -UseBasicParsing -TimeoutSec 30
        if ($response -and ($response.StatusCode -eq 200)) {
            $content = $response.Content
            if ($content -is [byte[]]) { $content = [System.Text.Encoding]::UTF8.GetString($content) }
            $passed = (($content -split "`r?`n")[0] -ceq 'Healthy')
        } else {
            $passed = $false
        }
    } catch {
        $passed = $false
    }
    if ($passed) { break }
    if ((Get-Date) -ge $deadline) { break }
    Start-Sleep -Seconds 10
}
if ($passed) {
    Write-Host "Web smoke test passed."
} else {
    Throw "Web smoke test failed"
}
