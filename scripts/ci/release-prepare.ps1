#!/usr/bin/env pwsh
#Requires -Version 7.4

<#
.SYNOPSIS
    The release's prepare hook (pipeline.json release.prepare, std-release std-v1.4; rollout step 12): lays out what
    std-release packages, from the packages the Build's build-linux job made (artifact churchbulletin-nuget-packages,
    downloaded to ./packages). It builds nothing: the binaries were built once, by the Build.

.DESCRIPTION
    1. The UI for the image: ClearMeasure.Bootcamp.UI.Server and its files from ChurchBulletin.UI.<version>.nupkg into
       ./built (the Dockerfile's input).
    2. The build facts the app serves at /_build (CAP-079): scripts/Write-BuildFacts.ps1 into built/build-facts.json,
       from this checkout and the artifacts of this Build run.
    3. The private build's word (the kit's decision 0046): artifact private-build of this run into the facts, by
       .github/private-build/add-private-build.ps1; a run without it leaves the facts as they are (SKIP line).
    4. The acceptance-test package for Octopus: Linux x64 only (Playwright's other drivers and the coverage collector
       dropped), as octopus-packages/ChurchBulletin.AcceptanceTests.<version>.zip.
    std-release then pushes packages/ChurchBulletin.Database.<version>.nupkg and that zip (release.packages), builds
    and pushes the image, and creates the release.

    Environment (std-release): VERSION, RUN_ID, RUN_URL, BUILT_AT, GH_TOKEN (this run's token: actions read).
#>
[CmdletBinding()]
param()
Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
$PSNativeCommandUseErrorActionPreference = $true
$ProgressPreference = 'SilentlyContinue'

foreach ($name in 'VERSION', 'RUN_ID', 'RUN_URL', 'BUILT_AT') {
    if (-not [Environment]::GetEnvironmentVariable($name)) { throw "release-prepare: $name is not set (std-release sets it)" }
}
$version = $env:VERSION

# 1. The UI for the image.
$package = Get-ChildItem -Path ./packages -Filter "ChurchBulletin.UI.$version.nupkg" | Select-Object -First 1
if (-not $package) { throw "ChurchBulletin.UI.$version.nupkg is not in the build's packages" }
Expand-Archive -LiteralPath $package.FullName -DestinationPath ./package-extract -Force
$dll = Get-ChildItem -Path ./package-extract -Filter 'ClearMeasure.Bootcamp.UI.Server.dll' -Recurse | Select-Object -First 1
if (-not $dll) { throw 'ClearMeasure.Bootcamp.UI.Server.dll not found in the UI package' }
New-Item -ItemType Directory -Path ./built -Force | Out-Null
Copy-Item -Path (Join-Path $dll.DirectoryName '*') -Destination ./built -Recurse -Force
Get-ChildItem -Path ./built -Include '*.nuspec', '[Content_Types].xml', '*.psmdcp' -Recurse | Remove-Item -Force
Remove-Item -Path ./built/_rels, ./built/package -Recurse -Force -ErrorAction SilentlyContinue

# 2. The build facts.
& ./scripts/Write-BuildFacts.ps1 -DownloadArtifacts -Version $version -RunId $env:RUN_ID -BuiltAt $env:BUILT_AT -OutputPath 'built/build-facts.json'

# 3. The private build's word.
$PSNativeCommandUseErrorActionPreference = $false
gh run download $env:RUN_ID --name private-build --dir word 2>&1 | Out-Null
$PSNativeCommandUseErrorActionPreference = $true
& ./.github/private-build/add-private-build.ps1 -FactsPath built/build-facts.json -Word word/private-build.json -Run $env:RUN_URL

# 4. The acceptance-test package for Octopus (Linux x64 only).
$source = Get-ChildItem -Path ./packages -Filter "ChurchBulletin.AcceptanceTests.$version.nupkg" | Select-Object -First 1
if (-not $source) { throw "ChurchBulletin.AcceptanceTests.$version.nupkg is not in the build's packages" }
$work = Join-Path ([IO.Path]::GetTempPath()) "acceptance-tests-$([Guid]::NewGuid().ToString('N'))"
Expand-Archive -LiteralPath $source.FullName -DestinationPath $work -Force
# -Force everywhere: on Linux, wildcards and Get-ChildItem skip dot-folders such as .playwright otherwise.
Get-ChildItem -Path $work -Recurse -Directory -Force | Where-Object {
    ($_.Parent.Name -eq 'node' -and $_.Parent.Parent.Name -eq '.playwright' -and $_.Name -ne 'linux-x64') -or
    ($_.Name -in @('CodeCoverage', 'BlazorDebugProxy') -and $_.Parent.FullName -eq $work)
} | Remove-Item -Recurse -Force
Remove-Item -Path (Join-Path $work '_rels'), (Join-Path $work 'package') -Recurse -Force -ErrorAction SilentlyContinue
Get-ChildItem -Path $work -Include '*.nuspec', '[Content_Types].xml' -Recurse -Force | Remove-Item -Force
if (-not (Test-Path -LiteralPath (Join-Path $work '.playwright' 'node' 'linux-x64'))) { throw 'The Playwright driver for linux-x64 is missing from the acceptance-test package' }
New-Item -ItemType Directory -Path ./octopus-packages -Force | Out-Null
$target = "./octopus-packages/ChurchBulletin.AcceptanceTests.$version.zip"
Compress-Archive -Path (Get-ChildItem -LiteralPath $work -Force).FullName -DestinationPath $target -CompressionLevel Optimal
"Acceptance tests: $([Math]::Round($source.Length / 1MB)) MB -> $([Math]::Round((Get-Item $target).Length / 1MB)) MB" >> $env:GITHUB_STEP_SUMMARY
Remove-Item -LiteralPath $work -Recurse -Force
