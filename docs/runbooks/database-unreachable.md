# Database unreachable (DB health check failing)

## Symptoms
- `/_healthcheck` answers `Unhealthy` (HTTP 503); `/_healthcheck/detailed` shows the `DataAccess` entry Unhealthy.
- `/_healthcheck` second line reads `databaseVersion: null` — the DbUp journal cannot be read.
- API calls needing the database fail with 500s.

## Impact
- Work-order reads and writes fail; the app is effectively down until the database is reachable.

## Triage
1. `curl -s https://<env-host>/_healthcheck/detailed` — confirm the `DataAccess` entry is Unhealthy and note its detail.
2. Open the Octopus project/environment for `<env>` and inspect the database service: SQL Server instance (or the SQLite fallback) is running and reachable.
3. `curl -s https://<env-host>/api/diagnostics` — compare environment name and uptime; if uptime is tiny the process just restarted (fresh connection failures expected briefly).

## Fix
- Database service down -> start it in the container app / Azure resource for that environment.
- Wrong connection settings -> the connection config is platform-injected (never in-repo); verify the platform variable for `<env>` is set and correct.
- Schema lag -> run the DbUp migrations for `src/Database/scripts/Update` against the environment database; `databaseVersion` should then show the highest applied script number.

## Escalate
If the database is up but `DataAccess` stays Unhealthy after migrations and a redeploy, raise an issue per [../support.md](../support.md) with the environment and build number.

## Related
- [health-endpoints.md](../health-endpoints.md) — `databaseVersion` line semantics.
- [database-migrations.md](../database-migrations.md) — DbUp script naming and application.
- [environments.md](../environments.md) — which Octopus project/environment to check.
