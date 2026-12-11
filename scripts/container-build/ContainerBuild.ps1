#Requires -Version 7.0
<#
.SYNOPSIS
  Runs PrivateBuild.ps1 or AcceptanceTests.ps1 inside a build container of its own.

.DESCRIPTION
  Each run gets a SQL Server container and a build container that shares its network namespace, named after a
  random run id. No port is published to the host and the checkout is copied in, not mounted, so any number
  of runs (in one checkout or in many) share nothing but the image and the NuGet package cache volume:
  no LocalDB database, no port 1433 or 7174, no bin/obj folders, no dotnet build server.

  The build's results (build/, crap-metrics/) are copied back to the checkout when the run ends.

  Dot-source this file; ContainerPrivateBuild.ps1 and ContainerAcceptanceTests.ps1 call Invoke-ContainerBuild.
  PrivateBuild.ps1 and AcceptanceTests.ps1 are unchanged: they are what runs inside the container.
  docs/conventions/container-build.md is the description for people.
#>

$script:ContainerBuildLabel = 'workorders.build'
$script:ContainerBuildStartedLabel = 'workorders.build.started'
$script:ContainerBuildOwnerLabel = 'workorders.build.owner'
$script:ContainerBuildHostLabel = 'workorders.build.host'
$script:ContainerBuildImageRepository = 'workorders-build'
$script:ContainerBuildNuGetVolume = 'workorders-build-nuget'
$script:ContainerBuildOrphanAgeHours = 6
$script:ContainerBuildPassThroughVariables = @(
    'AI_OpenAI_ApiKey', 'AI_OpenAI_Url', 'AI_OpenAI_Model',
    'BUILD_LOG_LEVEL', 'BUILD_BUILDNUMBER', 'BuildConfiguration', 'DatabaseAction'
)

function Test-DockerEngine {
    if (-not (Get-Command docker -ErrorAction SilentlyContinue)) { return $false }
    $version = & docker version --format '{{.Server.Version}}' 2>$null
    return ($LASTEXITCODE -eq 0 -and -not [string]::IsNullOrWhiteSpace($version))
}

function Get-PlaywrightVersion {
    param([Parameter(Mandatory = $true)][string]$RepoRoot)

    $props = Get-Content -LiteralPath (Join-Path $RepoRoot 'src/Directory.Packages.props') -Raw
    $match = [regex]::Match($props, 'Include="microsoft\.playwright\.nunit"\s+Version="([^"]+)"', 'IgnoreCase')
    if (-not $match.Success) {
        throw 'The version of microsoft.playwright.nunit was not found in src/Directory.Packages.props.'
    }

    return $match.Groups[1].Value
}

function Get-BuildImageTag {
    <#
    .SYNOPSIS
      The image a run uses: named by a hash of the Dockerfile and the Playwright version, so a change to either
      is a new image and an unchanged pair is found in the local image store.
    #>
    param(
        [Parameter(Mandatory = $true)][string]$DockerfileContent,
        [Parameter(Mandatory = $true)][string]$PlaywrightVersion
    )

    $normalized = ($DockerfileContent -replace "`r`n", "`n") + "`n" + $PlaywrightVersion
    $bytes = [System.Text.Encoding]::UTF8.GetBytes($normalized)
    $hash = [System.Convert]::ToHexString([System.Security.Cryptography.SHA256]::HashData($bytes)).ToLowerInvariant()
    return "$($script:ContainerBuildImageRepository):$($hash.Substring(0, 12))"
}

function ConvertTo-ContainerScriptArguments {
    <#
    .SYNOPSIS
      The command line of the script inside the container, from the parameters given outside it.
    #>
    param([Parameter(Mandatory = $true)][System.Collections.IDictionary]$BoundParameters)

    $arguments = [System.Collections.Generic.List[string]]::new()
    foreach ($name in ($BoundParameters.Keys | Sort-Object)) {
        $value = $BoundParameters[$name]
        if ($value -is [switch] -or $value -is [bool]) {
            if ([bool]$value) { $arguments.Add("-$name") }
            continue
        }

        if ([string]::IsNullOrEmpty([string]$value)) { continue }
        $arguments.Add("-$name")
        $arguments.Add([string]$value)
    }

    return , $arguments.ToArray()
}

function Get-ContainerBuildHostId {
    # Process ids mean something only where they were given out: this machine, and on Linux this PID namespace
    # (WSL distributions share one Docker engine and one machine name).
    if ($IsWindows) { return "win-$([Environment]::MachineName)" }

    $namespace = (& readlink /proc/self/ns/pid 2>$null) -replace '[^0-9]', ''
    return "linux-$([Environment]::MachineName)-$namespace"
}

function Test-ContainerBuildOwnerAlive {
    # True when the process that started a run is still there: same id, and not a later process that got the id.
    param([int]$OwnerProcessId, [long]$StartedUnixSeconds)

    $process = Get-Process -Id $OwnerProcessId -ErrorAction SilentlyContinue
    if ($null -eq $process) { return $false }

    try {
        $processStarted = ([DateTimeOffset]$process.StartTime).ToUnixTimeSeconds()
    }
    catch [System.ComponentModel.Win32Exception], [System.InvalidOperationException] {
        # Its start time cannot be read (another user's process): it is there, so the run is taken as alive.
        return $true
    }

    return $processStarted -le ($StartedUnixSeconds + 5)
}

function Get-ContainerBuildOrphans {
    <#
    .SYNOPSIS
      Of "<id> <unix seconds started> <owner process id> <host id>" lines, the ids of runs nobody owns any more:
      started on this host by a process that is gone (a killed session), or older than the age limit.
    #>
    param(
        [string[]]$Lines = @(),
        [Parameter(Mandatory = $true)][long]$NowUnixSeconds,
        [Parameter(Mandatory = $true)][string]$HostId,
        [scriptblock]$IsOwnerAlive = { param($OwnerProcessId, $Started) Test-ContainerBuildOwnerAlive -OwnerProcessId $OwnerProcessId -StartedUnixSeconds $Started },
        [int]$MaxAgeHours = $script:ContainerBuildOrphanAgeHours
    )

    $limit = $NowUnixSeconds - ($MaxAgeHours * 3600)
    foreach ($line in $Lines) {
        $parts = "$line".Trim() -split '\s+'
        $started = 0L
        $owner = 0
        if ($parts.Count -ne 4 -or -not [long]::TryParse($parts[1], [ref]$started) -or -not [int]::TryParse($parts[2], [ref]$owner)) {
            continue
        }

        $ownerGone = $parts[3] -eq $HostId -and -not (& $IsOwnerAlive $owner $started)
        if ($started -lt $limit -or $ownerGone) {
            $parts[0]
        }
    }
}
function Invoke-Docker {
    # Runs docker, lets its output through, and throws on a non-zero exit code.
    & docker @args
    if ($LASTEXITCODE -ne 0) {
        throw "docker $($args[0]) failed with exit code $LASTEXITCODE."
    }
}

function Remove-ContainerBuildOrphans {
    $now = [DateTimeOffset]::UtcNow.ToUnixTimeSeconds()
    $hostId = Get-ContainerBuildHostId
    $format = "{{.ID}} {{.Label `"$($script:ContainerBuildStartedLabel)`"}} {{.Label `"$($script:ContainerBuildOwnerLabel)`"}} {{.Label `"$($script:ContainerBuildHostLabel)`"}}"

    $containers = @(& docker ps -a --filter "label=$($script:ContainerBuildLabel)" --format $format 2>$null)
    foreach ($id in @(Get-ContainerBuildOrphans -Lines $containers -NowUnixSeconds $now -HostId $hostId)) {
        & docker rm -f -v $id *> $null
    }
}

function Initialize-BuildImage {
    param([Parameter(Mandatory = $true)][string]$RepoRoot)

    $dockerfile = Join-Path $PSScriptRoot 'Dockerfile'
    $playwrightVersion = Get-PlaywrightVersion -RepoRoot $RepoRoot
    $tag = Get-BuildImageTag -DockerfileContent (Get-Content -LiteralPath $dockerfile -Raw) -PlaywrightVersion $playwrightVersion

    & docker image inspect $tag *> $null
    if ($LASTEXITCODE -ne 0) {
        Write-Host "Building the build image $tag (the first run after a change to the Dockerfile or the Playwright version; several minutes)..."
        Invoke-Docker build --tag $tag --build-arg "PLAYWRIGHT_VERSION=$playwrightVersion" --file $dockerfile $PSScriptRoot
    }

    return $tag
}

function Get-SourceFileList {
    <#
    .SYNOPSIS
      What a run builds: the files git tracks plus the untracked ones it does not ignore, as they are in the
      working tree now. No bin, obj, build output or .git.
    #>
    param([Parameter(Mandatory = $true)][string]$RepoRoot)

    $files = @(& git -C $RepoRoot -c core.quotepath=off ls-files --cached --others --exclude-standard)
    if ($LASTEXITCODE -ne 0) {
        throw "git ls-files failed in $RepoRoot (exit code $LASTEXITCODE)."
    }

    # A tracked file deleted in the working tree is still listed.
    return @($files | Sort-Object -Unique | Where-Object { Test-Path -LiteralPath (Join-Path $RepoRoot $_) -PathType Leaf })
}

function Copy-SourceToContainer {
    param(
        [Parameter(Mandatory = $true)][string]$RepoRoot,
        [Parameter(Mandatory = $true)][string]$Container,
        [Parameter(Mandatory = $true)][string]$RunId
    )

    $scratch = Join-Path ([System.IO.Path]::GetTempPath()) $RunId
    New-Item -Path $scratch -ItemType Directory -Force | Out-Null
    try {
        $list = Join-Path $scratch 'files.txt'
        $archive = Join-Path $scratch 'source.tar'
        $files = Get-SourceFileList -RepoRoot $RepoRoot
        [System.IO.File]::WriteAllText($list, (($files -join "`n") + "`n"), [System.Text.UTF8Encoding]::new($false))

        & tar -cf $archive -C $RepoRoot -T $list
        if ($LASTEXITCODE -ne 0) {
            throw "tar could not archive the checkout (exit code $LASTEXITCODE)."
        }

        Invoke-Docker cp --quiet $archive "${Container}:/tmp/source.tar"
        Invoke-Docker exec $Container sh -c 'tar -xf /tmp/source.tar -C /work --no-same-owner && rm /tmp/source.tar'
        Write-Host "Copied $($files.Count) files into the build container."
    }
    finally {
        Remove-Item -LiteralPath $scratch -Recurse -Force -ErrorAction SilentlyContinue
    }
}

function Wait-SqlServerContainer {
    param(
        [Parameter(Mandatory = $true)][string]$Container,
        [Parameter(Mandatory = $true)][string]$Password,
        [int]$TimeoutSeconds = 180
    )

    $deadline = [DateTime]::UtcNow.AddSeconds($TimeoutSeconds)
    while ([DateTime]::UtcNow -lt $deadline) {
        & docker exec -e "SQLCMDPASSWORD=$Password" $Container /opt/mssql-tools18/bin/sqlcmd -S localhost -U sa -C -Q 'SELECT 1' *> $null
        if ($LASTEXITCODE -eq 0) { return }
        Start-Sleep -Seconds 2
    }

    throw "The SQL Server container '$Container' was not ready within $TimeoutSeconds seconds. docker logs $Container says why."
}

function Copy-ResultsFromContainer {
    param(
        [Parameter(Mandatory = $true)][string]$RepoRoot,
        [Parameter(Mandatory = $true)][string]$Container
    )

    foreach ($folder in @('build', 'crap-metrics')) {
        $target = Join-Path $RepoRoot $folder
        if (Test-Path -LiteralPath $target) {
            Remove-Item -LiteralPath $target -Recurse -Force -ErrorAction SilentlyContinue
        }

        & docker exec $Container test -d "/work/$folder" *> $null
        if ($LASTEXITCODE -eq 0) {
            & docker cp --quiet "${Container}:/work/$folder" $target *> $null
        }
    }
}

function Invoke-ContainerBuild {
    <#
    .SYNOPSIS
      Runs one of the two driver scripts in a build container of its own and throws when it fails.
    .PARAMETER Script
      PrivateBuild.ps1 or AcceptanceTests.ps1, as named in the checkout.
    .PARAMETER BoundParameters
      $PSBoundParameters of the driver script: passed on to the run inside the container.
    #>
    param(
        [Parameter(Mandatory = $true)]
        [ValidateSet('PrivateBuild.ps1', 'AcceptanceTests.ps1')]
        [string]$Script,

        [System.Collections.IDictionary]$BoundParameters = @{},

        [string]$RepoRoot = (Resolve-Path (Join-Path $PSScriptRoot '../..')).Path
    )

    $runId = 'wob-' + [Guid]::NewGuid().ToString('N').Substring(0, 10)
    $sqlContainer = "$runId-sql"
    $buildContainer = "$runId-build"
    $sqlPassword = 'Wo#' + [Guid]::NewGuid().ToString('N').Substring(0, 20) + 'aA1'
    $labels = @(
        '--label', $script:ContainerBuildLabel,
        '--label', "$($script:ContainerBuildStartedLabel)=$([DateTimeOffset]::UtcNow.ToUnixTimeSeconds())",
        '--label', "$($script:ContainerBuildOwnerLabel)=$PID",
        '--label', "$($script:ContainerBuildHostLabel)=$(Get-ContainerBuildHostId)"
    )
    $stopwatch = [Diagnostics.Stopwatch]::StartNew()
    $exitCode = 1

    if (-not (Test-DockerEngine)) {
        throw "Docker is not running. Start Docker Desktop (or the Docker engine) and run again, or run $Script itself to build on this machine."
    }

    Remove-ContainerBuildOrphans
    Write-Host "Running $Script in build container $buildContainer (SQL Server: $sqlContainer)."

    try {
        # First, so SQL Server starts while the image is found and the checkout is copied.
        Invoke-Docker run --detach --name $sqlContainer @labels `
            --env ACCEPT_EULA=Y --env "MSSQL_SA_PASSWORD=$sqlPassword" --env MSSQL_MEMORY_LIMIT_MB=2048 `
            mcr.microsoft.com/mssql/server:2022-latest | Out-Null

        $image = Initialize-BuildImage -RepoRoot $RepoRoot

        $environment = @(
            '--env', 'WORKORDERS_BUILD_CONTAINER=1',
            '--env', 'DATABASE_ENGINE=SQL-Container',
            '--env', 'SQL_EXTERNAL=true',
            '--env', "SQL_SA_PASSWORD=$sqlPassword",
            # As in the integration build's job (build.yml): the image has only the .NET 10 runtime, and
            # crap4dotnet targets .NET 8.
            '--env', 'DOTNET_ROLL_FORWARD=LatestMajor',
            '--env', 'NUGET_PACKAGES=/nuget/packages',
            # NuGet's locks between processes are files under its scratch folder. On the shared volume, runs that
            # restore the same package at once wait for each other; in each container's own /tmp they would not.
            '--env', 'NUGET_SCRATCH=/nuget/scratch'
        )
        foreach ($name in $script:ContainerBuildPassThroughVariables) {
            # Name only: docker reads the value from this process, so a key is never on a command line.
            if (-not [string]::IsNullOrEmpty([Environment]::GetEnvironmentVariable($name))) {
                $environment += @('--env', $name)
            }
        }

        # The build container joins the SQL Server container's network namespace: SQL Server is localhost,1433,
        # which is what src/Database trusts a self-signed certificate from, and the acceptance tests' server on
        # localhost:7174 is in that namespace too. Nothing of it is on the host.
        Invoke-Docker run --detach --init --name $buildContainer --network "container:$sqlContainer" @labels `
            --shm-size 1g --volume "$($script:ContainerBuildNuGetVolume):/nuget" @environment $image | Out-Null

        Copy-SourceToContainer -RepoRoot $RepoRoot -Container $buildContainer -RunId $runId
        Wait-SqlServerContainer -Container $sqlContainer -Password $sqlPassword

        $scriptArguments = ConvertTo-ContainerScriptArguments -BoundParameters $BoundParameters
        & docker exec --workdir /work $buildContainer pwsh -NoProfile -File "./$Script" @scriptArguments
        $exitCode = $LASTEXITCODE

        Copy-ResultsFromContainer -RepoRoot $RepoRoot -Container $buildContainer
    }
    finally {
        & docker rm -f -v $buildContainer $sqlContainer *> $null
    }

    $elapsed = $stopwatch.Elapsed.ToString('hh\:mm\:ss')
    if ($exitCode -ne 0) {
        throw "$Script failed in build container $buildContainer (exit code $exitCode, $elapsed). Results are in build/ and crap-metrics/."
    }

    Write-Host "$Script succeeded in build container $buildContainer ($elapsed). Results are in build/ and crap-metrics/."
}
