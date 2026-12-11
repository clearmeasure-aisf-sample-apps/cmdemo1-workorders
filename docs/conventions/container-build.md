# Build containers: ContainerPrivateBuild.ps1 and ContainerAcceptanceTests.ps1

`ContainerPrivateBuild.ps1` runs `PrivateBuild.ps1`, and `ContainerAcceptanceTests.ps1` runs `AcceptanceTests.ps1`,
inside a build container of its own. Any number of runs can go at once, in one checkout or in many worktrees, without
touching each other. `PrivateBuild.ps1` and `AcceptanceTests.ps1` themselves are unchanged and build on the machine.

## What a run shares, and what it does not

On the machine itself, two runs conflict on the LocalDB database `ChurchBulletin` (each run drops and recreates it),
on port 7174 (the acceptance tests' server), on port 1433 (a SQL Server container), on `bin/` and `obj/`, and on the
dotnet build server. In a build container, a run has its own of each:

| Per run (named `wob-<run id>`) | Shared by all runs |
|---|---|
| A SQL Server container (`wob-<run id>-sql`), with no port published to the host | The build image `workorders-build:<hash>` |
| A build container (`wob-<run id>-build`) in that container's network namespace, with a copy of the checkout in `/work` | The NuGet package cache, volume `workorders-build-nuget` |

The checkout is copied in, not mounted: the files git tracks plus untracked files it does not ignore, as they are in
the working tree when the run starts. Nothing the run builds is written to the checkout, except its results: when the
run ends, `build/` (test results, coverage, `compile.log`) and `crap-metrics/` are copied back, replacing what was
there. Then the containers are removed, whether the run passed, failed or was interrupted.

## Running

```powershell
pwsh -NoProfile -File ./ContainerPrivateBuild.ps1                    # PrivateBuild.ps1 in a build container
pwsh -NoProfile -File ./ContainerAcceptanceTests.ps1 -ShardNumber 2  # AcceptanceTests.ps1 in a build container
```

Docker Desktop (or a Docker engine on Linux) must be running; without it the script stops and says so.
`-databaseName`, `-ShardNumber` and `-ShardCount` are passed to the script inside the container. There is no
`-databaseServer` (the server is the run's own) and no `-Headful` (no desktop in a container): for those, run
`PrivateBuild.ps1` or `AcceptanceTests.ps1` on the machine.

## The image

`scripts/container-build/Dockerfile`: the .NET SDK image with go-sqlcmd, Chromium and its libraries for the Playwright
version in `src/Directory.Packages.props`, the HTTPS development certificate, and the CRAP audit's tools. The tag is a
hash of the Dockerfile and that Playwright version. The first run after either changes builds the image (several
minutes); every other run finds it in the local image store.

## Inside the container

`PrivateBuild.ps1` or `AcceptanceTests.ps1` runs, as it is, with `WORKORDERS_BUILD_CONTAINER=1`, `DATABASE_ENGINE=SQL-Container`,
`SQL_EXTERNAL=true` and a random `SQL_SA_PASSWORD`: `build.ps1` creates and migrates `ChurchBulletin` on the run's
own SQL Server, which is `localhost` because the two containers share a network namespace (so is the acceptance tests'
server, `https://localhost:7174`). `AI_OpenAI_ApiKey`, `AI_OpenAI_Url`, `AI_OpenAI_Model`,
`BUILD_LOG_LEVEL`, `BUILD_BUILDNUMBER`, `BuildConfiguration` and `DatabaseAction` are passed in when they are set.

## Capacity and cleanup

Each run needs about 2 GB for its SQL Server plus the memory of a build (and of Chromium and the server in an
acceptance run). The number of runs that fit is the memory and CPU given to Docker Desktop (Settings, Resources, or
`.wslconfig`).

A run whose session is killed cannot remove its containers. Every run first removes the build containers
(label `workorders.build`) of runs nobody owns any more: started on this machine by a process that is gone, or older
than six hours. To remove them all now, running ones included:

```powershell
docker ps -aq --filter label=workorders.build | ForEach-Object { docker rm -f -v $_ }
```

`docker volume rm workorders-build-nuget` empties the package cache.

## Code

`scripts/container-build/ContainerBuild.ps1` (`Invoke-ContainerBuild`), self-test
`scripts/container-build/ContainerBuild.Tests.ps1`, run by
`src/IntegrationTests/BuildGates/ContainerBuildScriptTests.cs`.
