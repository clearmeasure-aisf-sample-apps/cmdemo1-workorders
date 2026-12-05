# Monitoring: golden signals (Application Insights scheduled queries)

The four golden signals as Application Insights scheduled-query alerts. `scripts/appinsights/golden-signals-alerts.bicep` creates four `Microsoft.Insights/scheduledQueryRules` rules, each loading one KQL file from `scripts/appinsights/` with `loadTextContent`. Nothing in this PR deploys anything to Azure.

## The four signals, thresholds, and why

| Signal | KQL | Fires when | Severity | Why the threshold |
| --- | --- | --- | --- | --- |
| Error rate | `golden-error-rate.kql` | Failed requests over 5% of all requests in the last 5 minutes, with at least 20 requests; excludes `/_healthcheck` and `/_telemetry` | 1 | 5% is a high error rate for a service that normally succeeds; the 20-request floor stops a small sample from alarming. Probes and telemetry are excluded because they are diagnostics, not user traffic. |
| Latency p95 | `golden-latency-p95.kql` | p95 request duration over 1500 ms in the last 5 minutes, with at least 20 requests; same exclusions | 2 | 1.5 s p95 is slow for this app's request path; p95 targets the tail, not the average, and the 20-request floor keeps small samples out. |
| Traffic drop | `golden-traffic-drop.kql` | Requests in the last 15 minutes under 20% of the same 15 minutes one day earlier, only when yesterday had at least 50 | 2 | A day-over-day drop catches a dead or unreachable site; the 50-request floor avoids comparing quiet periods to each other. |
| Saturation | `golden-saturation.kql` | `performanceCounters` `% Processor Time Normalized` averaging over 85 in the last 10 minutes | 3 | 85% of all processors is near saturation; a 10-minute average avoids one spike. |

The app calls `UseAzureMonitor()` (`src/ChurchBulletin.ServiceDefaults/Extensions.cs`, Azure.Monitor.OpenTelemetry.AspNetCore 1.6.0). Since 1.4 that distro exports process performance counters to the `performanceCounters` table, including `% Processor Time Normalized` (process CPU divided by logical processor count), so the saturation rule reads that. The in-process LiveTelemetry `CpuPercent` (`/_telemetry`) is not exported to Application Insights and is not used.

## How this differs from the SQL dependency budget alert

The SQL dependency budget alert is one rule over a parameterized KQL with `{{SQL_BUDGET}}` and `{{LOOKBACK}}` tokens rendered by `Invoke-SqlDependencyBudget.ps1`; it fires when the query returns any row (a request over the SQL budget), over a 1h window with a 15m evaluation, severity 3, and `enabled` defaults to `true`. It is run hourly by the tdd workflow and checked for drift.

The golden signals are four rules in one Bicep template, each loading its KQL file directly with `loadTextContent`, with fixed thresholds written inside the KQL (no tokens, no render script, no drift check). Their windows and evaluation frequencies match each query (5 min; 2 days for the traffic drop, because the rule's window bounds the query and the comparison reaches back 1 day 15 minutes; 10 min), and `enabled` defaults to `false`, so deploying the template changes nothing until someone turns it on.

## Deploy and enable

The Bicep parameters are `appInsightsId` (component resource id), `actionGroupId` (empty = no notifications), `location`, and `enabled` (default `false`). To deploy and enable, from an identity that may deploy to the component's resource group:

```powershell
az deployment group create --name golden-signals-alerts --resource-group <component resource group> --subscription <subscription id> --template-file ./scripts/appinsights/golden-signals-alerts.bicep --parameters "appInsightsId=/subscriptions/<subscription id>/resourceGroups/<rg>/providers/Microsoft.Insights/components/<component>" "location=<component region>" "enabled=true"
```

Add `actionGroupId=<action group resource id>` to `--parameters` to notify someone. Nothing is deployed by this PR.

## Findings

- The in-process LiveTelemetry counters (`/_telemetry`) are not exported to Application Insights; alerts must use what the Azure Monitor distro exports (`requests`, `performanceCounters`). Observation, not a bug.
- The three request-based rules read `requests` exported by the Azure Monitor exporter (HTTP server spans), which the app does emit when `APPLICATIONINSIGHTS_CONNECTION_STRING` is set.
- No failure was reproduced here: the KQL and Bicep are static files, and the unit tests check their wiring without calling Azure.
