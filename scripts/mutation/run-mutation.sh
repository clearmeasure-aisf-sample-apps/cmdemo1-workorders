#!/usr/bin/env bash
set -euo pipefail

cd "$(dirname "$0")/../.."

dotnet tool restore
cd src
dotnet stryker --config-file stryker-config.json --output ../TestResults "$@"

find ../TestResults -name mutation-report.html | head -1
