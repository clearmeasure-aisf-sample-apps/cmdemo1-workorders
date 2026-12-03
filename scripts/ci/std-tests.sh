#!/usr/bin/env bash
# Unit and integration tests for the cmdemo1 pipeline standard (std-ci G3+G4), the same two runs as
# `. ./build.ps1; Build -UseSqlite`: integration tests on SQLite (no SQL Server in std-ci), so SqlServerOnly tests
# stay with the Integration Build (SQL container) and (Windows LocalDB) jobs in build.yml.
# std-ci appends its own arguments (trx logger, coverage collector, results directory); they are passed to both runs.
set -euo pipefail
ROOT="$(cd "$(dirname "$0")/../.." && pwd)"
export DATABASE_ENGINE=SQLite
export ConnectionStrings__SqlConnectionString="${ConnectionStrings__SqlConnectionString:-Data Source=ChurchBulletin.db}"
ARGS=()
for a in "$@"; do
  # --results-directory is relative to where std-ci runs (the repository root); the runs below change directory.
  if [ "${prev:-}" = "--results-directory" ] && [[ "$a" != /* ]]; then a="$ROOT/$a"; fi
  ARGS+=("$a"); prev="$a"
done
COMMON=(/p:CopyLocalLockFileAssemblies=true -nologo -c Release --no-build --no-restore --settings "$ROOT/coverlet.runsettings")
(cd "$ROOT/src/UnitTests" && dotnet test "${COMMON[@]}" "${ARGS[@]}")
(cd "$ROOT/src/IntegrationTests" && dotnet test "${COMMON[@]}" --filter "Category!=SqlServerOnly" "${ARGS[@]}")
