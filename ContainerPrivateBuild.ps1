<#
.SYNOPSIS
  Runs PrivateBuild.ps1 inside a build container of its own, so any number of runs can go at once.
  See docs/conventions/container-build.md.
#>
param (
    [Parameter(Mandatory=$false)]
    [string]$databaseName = ""
)

. (Join-Path $PSScriptRoot "scripts/container-build/ContainerBuild.ps1")
Invoke-ContainerBuild -Script "PrivateBuild.ps1" -BoundParameters $PSBoundParameters