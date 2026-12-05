$ErrorActionPreference = "Stop"
$ScriptDir = Split-Path $MyInvocation.MyDefinitionPath
$RepoRoot = Split-Path (Split-Path $ScriptDir)

Push-Location $RepoRoot
dotnet tool restore
Push-Location (Join-Path $RepoRoot "src")
dotnet stryker --config-file stryker-config.json --output ../TestResults @args
Pop-Location
Pop-Location

$html = Get-ChildItem -Path (Join-Path $RepoRoot "TestResults") -Recurse -Filter "mutation-report.html" | Select-Object -First 1
if ($html) { $html.FullName }
