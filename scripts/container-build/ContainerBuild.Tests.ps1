#Requires -Version 7.0
<#
.SYNOPSIS
  Self-test of the decisions in ContainerBuild.ps1 that need no Docker engine.
  Run by src/IntegrationTests/BuildGates/ContainerBuildScriptTests.cs; exits 1 on the first failure.
#>
$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot 'ContainerBuild.ps1')

function Assert-Equal {
    param($Expected, $Actual, [string]$Because)

    if ("$Expected" -ne "$Actual") {
        throw "$Because`: expected '$Expected' but was '$Actual'."
    }
}

# The image tag.
$tag = Get-BuildImageTag -DockerfileContent "FROM a`nRUN b`n" -PlaywrightVersion '1.61.0'
if ($tag -notmatch '^workorders-build:[0-9a-f]{12}$') { throw "Unexpected image tag '$tag'." }
Assert-Equal $tag (Get-BuildImageTag -DockerfileContent "FROM a`r`nRUN b`r`n" -PlaywrightVersion '1.61.0') 'Line endings do not change the tag'
if ($tag -eq (Get-BuildImageTag -DockerfileContent "FROM a`nRUN c`n" -PlaywrightVersion '1.61.0')) {
    throw 'A changed Dockerfile must change the tag.'
}
if ($tag -eq (Get-BuildImageTag -DockerfileContent "FROM a`nRUN b`n" -PlaywrightVersion '1.62.0')) {
    throw 'A changed Playwright version must change the tag.'
}

# The Playwright version of this checkout.
$repoRoot = (Resolve-Path (Join-Path $PSScriptRoot '../..')).Path
if ((Get-PlaywrightVersion -RepoRoot $repoRoot) -notmatch '^\d+\.\d+\.\d+') {
    throw 'The Playwright version was not read from src/Directory.Packages.props.'
}

# The command line inside the container.
$arguments = ConvertTo-ContainerScriptArguments -BoundParameters @{
    databaseName = 'Mine'
    ShardNumber  = 3
    Headful      = [switch]$false
    Extra        = [switch]$true
    Empty        = ''
}
Assert-Equal '-databaseName Mine -Extra -ShardNumber 3' ($arguments -join ' ') 'Parameters passed into the container'
Assert-Equal 0 (ConvertTo-ContainerScriptArguments -BoundParameters @{}).Count 'No parameters'

# Runs left behind by a killed session.
$now = 1000000
$recent = $now - 3600
$orphans = @(Get-ContainerBuildOrphans -NowUnixSeconds $now -HostId 'here' -MaxAgeHours 6 `
    -IsOwnerAlive { param($OwnerProcessId, $Started) $OwnerProcessId -eq 11 } -Lines @(
    "old-alive $($now - 7 * 3600) 11 here",
    "young-alive $recent 11 here",
    "young-dead $recent 22 here",
    "young-elsewhere $recent 22 another-host",
    'unlabelled',
    ''
))
Assert-Equal 'old-alive,young-dead' ($orphans -join ',') 'Runs past the age limit, or whose owner on this host is gone, are removed'
Assert-Equal $true (Test-ContainerBuildOwnerAlive -OwnerProcessId $PID -StartedUnixSeconds ([DateTimeOffset]::UtcNow.ToUnixTimeSeconds())) 'This process owns a run it started now'
Assert-Equal $false (Test-ContainerBuildOwnerAlive -OwnerProcessId $PID -StartedUnixSeconds 1000) 'A process younger than the run is not its owner'
if ([string]::IsNullOrWhiteSpace((Get-ContainerBuildHostId))) { throw 'The host id is empty.' }
# What is copied in: tracked and untracked files that exist, nothing git ignores.
$scratch = Join-Path ([System.IO.Path]::GetTempPath()) ("container-build-test-" + [Guid]::NewGuid().ToString('N'))
New-Item -Path (Join-Path $scratch 'src/bin') -ItemType Directory -Force | Out-Null
try {
    & git -C $scratch init --quiet
    Set-Content -LiteralPath (Join-Path $scratch '.gitignore') -Value 'bin/'
    Set-Content -LiteralPath (Join-Path $scratch 'src/tracked.cs') -Value 'a'
    Set-Content -LiteralPath (Join-Path $scratch 'src/deleted.cs') -Value 'b'
    Set-Content -LiteralPath (Join-Path $scratch 'src/bin/output.dll') -Value 'c'
    & git -C $scratch add --all
    Remove-Item -LiteralPath (Join-Path $scratch 'src/deleted.cs')
    Set-Content -LiteralPath (Join-Path $scratch 'src/untracked.cs') -Value 'd'

    $files = Get-SourceFileList -RepoRoot $scratch
    Assert-Equal '.gitignore,src/tracked.cs,src/untracked.cs' ($files -join ',') 'Files copied into the container'
}
finally {
    Remove-Item -LiteralPath $scratch -Recurse -Force -ErrorAction SilentlyContinue
}

Write-Host 'container build self-test passed.'
