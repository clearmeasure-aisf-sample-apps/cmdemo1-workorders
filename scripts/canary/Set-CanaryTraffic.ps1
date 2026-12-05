# Requires pwsh 7. Usage: -ResourceGroup <rg> -AppName <app> -CanaryPercent <0..100> [-WhatIf].
# Assumes `az login` already done; no login code, no secrets.
param(
    [Parameter(Mandatory = $true)][string]$ResourceGroup,
    [Parameter(Mandatory = $true)][string]$AppName,
    [Parameter(Mandatory = $true)][int]$CanaryPercent,
    [switch]$WhatIf
)

if ($CanaryPercent -lt 0 -or $CanaryPercent -gt 100) {
    throw "CanaryPercent must be between 0 and 100"
}

$stable = $AppName + "-stable"
$latest = $AppName + "-latest"

if ($WhatIf) {
    $azAvailable = $null
    try { $azAvailable = az --version 2>&1 } catch { $azAvailable = $null }
    if ($azAvailable) {
        $revisions = (az containerapp revision list --resource-group $ResourceGroup --name $AppName --query "[].revisionName" -o json 2>&1) -split "`n" | Select-Object -Last 2
        if ($revisions.Count -eq 2) { $stable = $revisions[0]; $latest = $revisions[1] }
    }
    $stableWeight = 100
    $latestWeight = 0
    if ($CanaryPercent -eq 100) { $latestWeight = 100 } elseif ($CanaryPercent -gt 0) { $latestWeight = $CanaryPercent; $stableWeight = 100 - $CanaryPercent }
    $setTraffic = "az containerapp ingress traffic set --resource-group $ResourceGroup --name $AppName --revision-weight $stable=$stableWeight $latest=$latestWeight"
    $setMode = $null
    if ($CanaryPercent -eq 100) { $setMode = "az containerapp revision set-mode --resource-group $ResourceGroup --name $AppName --mode single" }
    Write-Host $setTraffic
    if ($setMode) { Write-Host $setMode }
    exit 0
}

$revisions = az containerapp revision list --resource-group $ResourceGroup --name $AppName --query "[].revisionName" -o json
$latest = ($revisions | Select-Object -Last 1).Trim('"')
$stable = ($revisions | Select-Object -First 1).Trim('"')

$stableWeight = 100
$latestWeight = 0
if ($CanaryPercent -eq 100) { $latestWeight = 100 } elseif ($CanaryPercent -gt 0) { $latestWeight = $CanaryPercent; $stableWeight = 100 - $CanaryPercent }

az containerapp ingress traffic set --resource-group $ResourceGroup --name $AppName --revision-weight $stable=$stableWeight $latest=$latestWeight
if ($CanaryPercent -eq 100) {
    az containerapp revision set-mode --resource-group $ResourceGroup --name $AppName --mode single
}
