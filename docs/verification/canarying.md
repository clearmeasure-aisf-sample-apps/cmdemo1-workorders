# Canarying / traffic shaping (Container App)

`src/Core/ContainerARM.json` deploys one `Microsoft.App/containerApps` resource. It now carries two
parameters: `canaryWeight` (int, default 0, min 0, max 100) and `stableRevisionName` (string, default `""`).

- `configuration.activeRevisionsMode` is `[if(greater(parameters('canaryWeight'), 0), 'Multiple', 'Single')]`.
- `ingress.traffic` is: when `canaryWeight > 0`, an array of two entries — the named stable revision at
  weight `100 - canaryWeight` and `latestRevision: true` at weight `canaryWeight`; otherwise a single entry
  `latestRevision: true` at weight 100.

With the defaults (`canaryWeight = 0`), the deployed result is identical to before the change: Single mode,
latest revision at 100%.

## How a canary release works here

1. Deploy with `canaryWeight=10` and `stableRevisionName=<current stable revision name>`. This creates a
   Multiple-revision state: 90% stable, 10% latest.
2. Watch the new revision: `/_telemetry` error rate and App Insights failures (the app's
   `OpenTelemetry.ConnectionString` points at App Insights).
3. If healthy, promote:
   `pwsh scripts/canary/Set-CanaryTraffic.ps1 -ResourceGroup <rg> -AppName <app> -CanaryPercent 50`
   then `-CanaryPercent 100`. At 100 the script promotes (latest=100) and then
   `az containerapp revision set-mode --mode single`, so the old revision is retired.
4. If unhealthy, roll back: `-CanaryPercent 0` (stable=100, latest gets no traffic).
5. `-WhatIf` prints the exact `az containerapp ingress traffic set` (and `set-mode`) commands without
   running them; when `az` is not installed it falls back to placeholder revision names `<stable>`/`<latest>`.

## Octopus impact

Nothing in `.octopus/` was changed. The deploy process still passes no `canaryWeight`, so the effective
deployment behaviour is exactly today's (Single mode, latest 100%). Canarying is opt-in via the ARM
parameters only.

## Findings (from reading the template)

- The container definition has no liveness or readiness probes — the Container App has no built-in health
  probes in this template; readiness relies on the app's own `/healthcheck`/`/_healthcheck` endpoints.
  (Finding, not a reproduced failure.)
- `scale.maxReplicas` is 1 with `http.concurrentRequests` 1, so canary weight only splits ingress between
  revisions, not replica count.
- `registry_password`/`connection_string` are `SecureString` parameters with non-empty default values in
  the template file itself; real deploys must override them (the repo rule bans committed secrets, so these
  defaults are placeholders only).
