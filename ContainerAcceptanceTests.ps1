<#
.SYNOPSIS
  Runs AcceptanceTests.ps1 inside a build container of its own, so any number of runs can go at once.
  Browsers are headless: for -Headful, run AcceptanceTests.ps1 on this machine.
  See docs/conventions/container-build.md.
#>
param (
    [Parameter(Mandatory=$false)]
    [string]$databaseName = "",

    [Parameter(Mandatory=$false)]
    [ValidateRange(0, 6)]
    [int]$ShardNumber = 0,

    [Parameter(Mandatory=$false)]
    [int]$ShardCount = 6
)

. (Join-Path $PSScriptRoot "scripts/container-build/ContainerBuild.ps1")
Invoke-ContainerBuild -Script "AcceptanceTests.ps1" -BoundParameters $PSBoundParameters