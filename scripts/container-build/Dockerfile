# The build container of PrivateBuild.ps1 and AcceptanceTests.ps1 (scripts/container-build/ContainerBuild.ps1).
# Everything a run needs is in the image, so a run downloads nothing but NuGet packages (a shared volume).
# The tag is a hash of this file and the Playwright version: change either and the next run builds a new image.
FROM mcr.microsoft.com/dotnet/sdk:10.0

# The version of microsoft.playwright.nunit in src/Directory.Packages.props; its browser build is baked in.
ARG PLAYWRIGHT_VERSION

ENV DEBIAN_FRONTEND=noninteractive \
    DOTNET_CLI_TELEMETRY_OPTOUT=1 \
    DOTNET_NOLOGO=1 \
    PLAYWRIGHT_BROWSERS_PATH=/ms-playwright \
    PATH="${PATH}:/root/.dotnet/tools"

# sudo: scripts/ci/AptResilience.ps1 calls it. sqlcmd (go-sqlcmd): BuildFunctions.ps1 uses it in place of the
# SqlServer PowerShell module to drop and create the database on the SQL Server sidecar.
ARG SQLCMD_VERSION=1.11.0
RUN apt-get update \
    && apt-get install -y --no-install-recommends sudo ca-certificates bzip2 \
    && rm -rf /var/lib/apt/lists/* \
    && arch="$(dpkg --print-architecture)" \
    && curl -fsSL "https://github.com/microsoft/go-sqlcmd/releases/download/v${SQLCMD_VERSION}/sqlcmd-linux-${arch}.tar.bz2" -o /tmp/sqlcmd.tar.bz2 \
    && tar -xjf /tmp/sqlcmd.tar.bz2 -C /usr/local/bin sqlcmd \
    && rm /tmp/sqlcmd.tar.bz2 \
    && sqlcmd --version

# Chromium and its system libraries, for the acceptance tests.
RUN mkdir /tmp/playwright-install \
    && cd /tmp/playwright-install \
    && dotnet new console --output . --name PlaywrightInstall \
    && dotnet add package Microsoft.Playwright --version "${PLAYWRIGHT_VERSION}" \
    && dotnet build --output out \
    && pwsh out/playwright.ps1 install chromium --with-deps \
    && cd / \
    && rm -rf /tmp/playwright-install /root/.nuget/packages /var/lib/apt/lists/*

# Kestrel serves https://localhost:7174 to the acceptance tests; SDK images do not create the certificate.
RUN dotnet dev-certs https

# The tools scripts/crap/run-crap-audit.ps1 needs (it updates them itself when its versions move).
RUN dotnet tool install --global crap4dotnet --version 0.1.1 \
    && dotnet tool install --global dotnet-script --version 2.0.0

RUN git config --system --add safe.directory '*'

WORKDIR /work
CMD ["sleep", "infinity"]
