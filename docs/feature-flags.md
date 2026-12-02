# Feature flags

Feature flags are evaluated at runtime on the server through OpenFeature (`Octopus.OpenFeature` 4.0.0) and enforced at every toggle point: MediatR bus (`[RequiresFeature]` via `FeatureFlagBehavior`), MVC API controllers (`[RequiresFeature]` via `FeatureFlagActionFilter`), gRPC (`GrpcFeatureFlagInterceptor`), MCP HTTP & tool execution (`McpServerApplication.UseMcpFeatureGate`, `FeatureDisabledToolFilter`, `ToolProvider`), WebSockets and realtime broadcast (`RealtimeNotificationWebSocketMiddleware`, `ServerRealtimeBus`), background workers (`AutoReformatAgentService`, `AiBotWorkOrderSaga`), LLM services (`TranslationService`), and Blazor UI nav/routes/components.

The centralized catalog of kebab-case flag keys, defaults, and parent dependencies lives in `FeatureFlagNames` and `FeatureFlagCatalog` (`src/Core/FeatureFlags/`).

## Complete flag catalog

| Key (kebab-case) | Octopus Display Name | Wave | Default (code / `appsettings.json`) | Dependencies | What it gates |
| --- | --- | --- | --- | --- | --- |
| `show-priority-badges` | Show Priority Badges | 1 (Cosmetic & read-only) | `true` | None | High-priority badge styling on Work Order Search table and board. |
| `early-access-banner` | Early Access Banner | 1 (Cosmetic & read-only) | `false` | None | Early-access status banner on Work Order Search. |
| `dark-mode` | Dark Mode | 1 (Cosmetic & read-only) | `true` | None | Header dark-mode toggle (`MainLayout`) and Appearance switch (`/settings`). |
| `board-view` | Board View | 1 (Cosmetic & read-only) | `true` | None | Table/Board view toggle and Kanban board on Work Order Search (falls back to Table even on `?View=Board`). |
| `work-order-print` | Work Order Print | 1 (Cosmetic & read-only) | `true` | None | Print action link (`WorkOrderManage`) and `/workorder/print/{Number}` route (`WorkOrderPrint`). |
| `status-history` | Status History | 1 (Cosmetic & read-only) | `true` | None | Status change timeline (`WorkOrderManage`) and `WorkOrderStatusHistoryQuery`. |
| `sla-health-card` | SLA Health Card | 1 (Cosmetic & read-only) | `true` | None | Sidebar SLA health card (`NavMenu` / `SlaHealthCard`) and `SlaHealthQuery`. |
| `reports` | Reports | 1 (Cosmetic & read-only) | `true` | None | Reports nav link (`NavMenu`), `/reports` route (`Reports`), and `WorkOrderReportsQuery`. |
| `notifications-panel` | Notifications Panel | 1 (Cosmetic & read-only) | `true` | None | Header notifications bell/panel (`MainLayout` / `NotificationsBell`) and `NotificationsPanelQuery`. |
| `global-search` | Global Search | 1 (Cosmetic & read-only) | `true` | None | Header global search input and keyboard shortcut (`MainLayout` / `GlobalSearchBox`). |
| `building-management` | Building Management | 2 (Operational) | `false` (`true` in Development) | None | Buildings & Rooms nav link, `/admin/buildings` route, `BuildingRoomSummaryQuery`, and `WorkOrderBuildingsQuery`. |
| `vendor-management` | Vendor Management | 2 (Operational) | `false` (`true` in Development) | None | Vendors section on `/admin/teams`, `VendorsQuery`, `CreateVendorCommand`, and MCP `list-vendors` / `create-vendor`. |
| `team-management` | Team Management | 2 (Operational) | `true` | None | Teams & Workload sections on `/admin/teams` (and `/admin/teams` nav link when both team and vendor flags are off), `TeamsQuery`, `CreateTeamCommand`, `EmployeeWorkLoadSummaryQuery`, `EmployeeWorkLoadQuery`, and MCP `list-teams` / `create-team`. |
| `waiting-on-vendor` | Waiting on Vendor | 2 (Operational) | `true` | None | Waiting on Vendor search filter switch, Manage action buttons, bulk status options, and `InProgressToWaitingOnVendorCommand`, `WaitingOnVendorToInProgressCommand`, `WaitingOnVendorToCancelledCommand`. |
| `saved-search-views` | Saved Search Views | 2 (Operational) | `true` | None | Saved views menu (`SearchSavedViewsMenu`) on Work Order Search and `SavedSearchViewsQuery`, `SaveSearchViewCommand`, `DeleteSearchViewCommand`. |
| `bulk-actions` | Bulk Actions | 2 (Operational) | `true` | None | Multi-row selection checkboxes (`WorkOrderSearchTable`), selection counter, `WorkOrderBulkActionBar`, and `WorkOrdersByNumbersQuery`. |
| `work-order-attachments` | Work Order Attachments | 2 (Operational) | `true` | None | Attachment lists (`WorkOrderManage`, `WorkOrderPrint`), `WorkOrderAttachmentsQuery`, `AddAttachmentMetadataCommand`, `RemoveAttachmentCommand`, and MCP `list-work-order-attachments`. |
| `csv-export` | CSV Export | 2 (Operational) | `true` | None | CSV export buttons on Work Order Search, `WorkOrderBulkActionBar`, and Reports. |
| `bulk-import` | Bulk Import | 2 (Operational) | `true` | None | `POST /api/work-orders/bulk-import` and `/api/v1.0/work-orders/bulk-import` (`WorkOrdersBulkImportController`). |
| `dated-work-orders` | Dated Work Orders | 2 (Operational) | `true` | None | `CreateDatedWorkOrdersCommand` and MCP `create-dated-work-orders`. |
| `voice-dictation` | Voice Dictation | 2 (Operational) | `true` | None | Browser speech-recognition dictation buttons and listener setup on `WorkOrderManage`. |
| `speech-read-aloud` | Speech Read Aloud | 2 (Operational) | `true` | None | Speaker read-aloud buttons on `WorkOrderManage`. |
| `ai-assistant` | AI Assistant | 3 (AI) | `true` | None | Parent AI flag. Gates AI Assistant nav link (`NavMenu`), header/footer Help links (`MainLayout`, `AppFooter`), `/ai-agent` route (`ApplicationChat`), `ApplicationChatQuery`, and all Wave 3 AI child flags. |
| `work-order-chat` | Work Order Chat | 3 (AI) | `true` | `ai-assistant` | Per-work-order AI chat panel (`WorkOrderManage` / `WorkOrderChat`) and `WorkOrderChatQuery`. |
| `work-order-auto-reformat` | Work Order Auto Reformat | 3 (AI) | `true` | `ai-assistant` | Background draft work-order reformatting in `AutoReformatAgentService` and `ReformatWorkOrderCommand`. |
| `ai-bot-worker` | AI Bot Worker | 3 (AI) | `true` | `ai-assistant` | Worker NServiceBus saga `AiBotWorkOrderSaga` automated bot work-order processing. |
| `ai-translation` | AI Translation | 3 (AI) | `true` | `ai-assistant` | LLM translation in `TranslationService` (returns original text without LLM call when disabled). |
| `mcp-server` | MCP Server | 4 (Integrations) | `true` | None | `/mcp` HTTP endpoints (`UI.Server` and `McpServer`), `FeatureDisabledToolFilter`, and `ToolProvider` AI tool discovery. |
| `grpc-api` | gRPC API | 4 (Integrations) | `true` | None | `WorkOrdersGrpcService` unary calls (`Ping`, `GetWorkOrderByNumber`) via `GrpcFeatureFlagInterceptor`. |
| `realtime-notifications` | Realtime Notifications | 4 (Integrations) | `true` | None | `/ws/notifications` WebSocket upgrades (`RealtimeNotificationWebSocketMiddleware`) and `ServerRealtimeBus` event broadcasts. |
| `api-tools` | API Tools | 4 (Integrations) | `true` | None | `/api/tools/due-date-check` and `/api/tools/work-order-statuses` (`ToolsDueDateCheckController`, `ToolsWorkOrderStatusesController`). |
| `status-counts-api` | Status Counts API | 4 (Integrations) | `true` | None | `/api/work-orders/status-counts` (`WorkOrderStatusCountsController`), leaving Core Dashboard `WorkOrderCountByStatusQuery` enabled. |

## Core always-on surface (unflagged)

Core capabilities remain always on regardless of tenant flags: authentication/login, `/_healthcheck` & diagnostics/telemetry probes, home Dashboard status counts, core work-order create/edit/assign/begin/complete/cancel/shelve lifecycle, core work-order search & filters, and employee directory lookups.

## Minimal new-tenant baseline

To start a new tenant deployment with minimal capabilities and progressively roll out Waves 1 -> 2 -> 3 -> 4, configure all 32 keys to `false` in Octopus Feature Flags (or via the `FeatureFlags` configuration section):

```json
{
  "FeatureFlags": {
    "show-priority-badges": false,
    "early-access-banner": false,
    "dark-mode": false,
    "board-view": false,
    "work-order-print": false,
    "status-history": false,
    "sla-health-card": false,
    "reports": false,
    "notifications-panel": false,
    "global-search": false,
    "building-management": false,
    "vendor-management": false,
    "team-management": false,
    "waiting-on-vendor": false,
    "saved-search-views": false,
    "bulk-actions": false,
    "work-order-attachments": false,
    "csv-export": false,
    "bulk-import": false,
    "dated-work-orders": false,
    "voice-dictation": false,
    "speech-read-aloud": false,
    "ai-assistant": false,
    "work-order-chat": false,
    "work-order-auto-reformat": false,
    "ai-bot-worker": false,
    "ai-translation": false,
    "mcp-server": false,
    "grpc-api": false,
    "realtime-notifications": false,
    "api-tools": false,
    "status-counts-api": false
  }
}
```

Wait to enable Wave 3 child flags (`work-order-chat`, `work-order-auto-reformat`, `ai-bot-worker`, `ai-translation`) until `ai-assistant` is enabled for the tenant (all four require `ai-assistant` to evaluate to `true`).

## Where values come from

`RuntimeFeatureFlagEvaluator` (`src/DataAccess/FeatureFlags/`) answers every server-side evaluation:

1. **Parent dependencies.** Every parent flag in `FeatureFlagCatalog.GetAllRequiredFlags(key)` must evaluate to `true` first; if any parent is `false`, the child flag evaluates to `false`.
2. **Octopus Feature Flags through OpenFeature.** Active when `Octopus:FeatureFlags:ClientIdentifier` has a value (environment variable `Octopus__FeatureFlags__ClientIdentifier`, injected from Octopus variable `Octopus.FeatureFlags.ClientIdentifier` — never commit or print a real value). Tries kebab-case (`building-management`), compact lowercase legacy slug (`buildingmanagement`), then PascalCase (`BuildingManagement`).
3. **`FeatureFlags` configuration section**, e.g. `FeatureFlags:building-management` or legacy `FeatureFlags:BuildingManagement`. Highest-precedence provider wins across alias keys. Any non-boolean string counts as `false`.
4. **Catalog code default (`FeatureFlagCatalog.GetDefault`).** New Wave 1–4 flags default to `true` in code and `src/UI/Server/appsettings.json` so existing `tdd`, `uat`, and `prod` environments preserve behavior until Octopus toggles a flag off; unknown flags fail closed (`false`).

## Enforcing and reading flags

- **MediatR requests:** `[RequiresFeature(FeatureFlagNames.X)]` on the request record (`FeatureFlagBehavior<TRequest, TResponse>`).
- **MVC controllers / actions:** `[RequiresFeature(FeatureFlagNames.X)]` (`FeatureFlagActionFilter`, returning 403 `application/problem+json`).
- **gRPC / MCP / WebSockets / Workers / LLM:** `GrpcFeatureFlagInterceptor`, `McpServerApplication.UseMcpFeatureGate`, `FeatureDisabledToolFilter`, `ToolProvider`, `RealtimeNotificationWebSocketMiddleware`, `ServerRealtimeBus`, `AutoReformatAgentService`, `AiBotWorkOrderSaga`, and `TranslationService` all check `IFeatureFlagEvaluator` or `FeatureFlagsQuery`.
- **Blazor WASM / UI:** `IFeatureFlags` (`BusFeatureFlags`) fetches `FeatureFlagsQuery(userName)` from the server once per scope, refreshes automatically on sign-in/sign-out, enforces parent dependencies, and falls back to `FeatureFlagCatalog.IsDefaultEnabledWithDependencies` on remoting failure.
- **HTTP:** `GET /api/features/flags` (and `/api/v1.0/features/flags`) and `GET /api/diagnostics` (`featureFlags` property) expose the current boolean map for every catalog key.
