# C4 refresh diagram set

A brand-new C4 architecture set for the Work Order Management System, authored from a full
repository analysis (December 2026). PlantUML sources use the shared theme
(`../templates/plantuml-theme.puml`) and the C4-PlantUML library pinned to `release/1-0`.

Render from the repository root:

```powershell
pwsh arch/render-diagrams.ps1
```

or render just this set with the pinned Docker image:

```bash
docker run --rm -v "$PWD:/workspace" -w /workspace plantuml/plantuml:1.2026.2 \
  -tpng /workspace/arch/c4-refresh/c4-01-system-context.puml
```

## Contents

| File | C4 level | Subject |
|------|----------|---------|
| [c4-01-system-context.puml](c4-01-system-context.puml) | Level 1 — System Context | Users (church staff, administrators, AI bot, MCP clients), external systems (Azure OpenAI, Application Insights, ACR) |
| [c4-02-containers.puml](c4-02-containers.puml) | Level 2 — Containers | Blazor WASM client, UI.Server host, Worker endpoint, SQL Server (app data + nServiceBus schema) |
| [c4-03-component-server.puml](c4-03-component-server.puml) | Level 3 — Components | UI.Server: pages, Web API, gRPC, /mcp, realtime WebSocket, guards, MediatR IBus, NServiceBus endpoint, auto-reformat agent |
| [c4-04-component-core-data.puml](c4-04-component-core-data.puml) | Level 3 — Components | Core domain (WorkOrder aggregate, statuses, state commands, queries, flags, import) and DataAccess (handlers, EF Core DataContext, DistributedBus), DbUp migrations |
| [c4-05-component-worker-ai.puml](c4-05-component-worker-ai.puml) | Level 3 — Components | Worker NServiceBus endpoint, AiBotWorkOrder saga, LlmGateway (Azure OpenAI via Microsoft.Extensions.AI), MCP tool providers |
| [c4-06-deployment.puml](c4-06-deployment.puml) | Deployment | GitHub Actions → ACR → Octopus Deploy → Azure Container Apps (tdd / uat / prod); local Aspire development |

## Authoring notes

- This PlantUML build (1.2026.2) does not accept `node`/`deployment`/`actor` keywords or the
  `element id "label" as alias` combination in grouping syntax; elements are declared as
  `element "Label" as alias` and relationships use arrow syntax (`a --> b : label`).
- `C4_Deployment.puml` is not published on the pinned `release/1-0` tag, so the deployment
  diagram uses native PlantUML deployment elements.
- Feature-flag gating is documented in the diagrams because most AI and integration surfaces
  are behind `[RequiresFeature]` flags (see `docs/feature-flags.md` and
  `src/Core/FeatureFlags/FeatureFlagNames.cs`).