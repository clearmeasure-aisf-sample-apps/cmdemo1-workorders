# Feature flags

Feature flags are evaluated at runtime on the server and enforced at every toggle point: MediatR bus (`[RequiresFeature]` via `FeatureFlagBehavior`), MVC API controllers (`[RequiresFeature]` via `FeatureFlagActionFilter`), background services, integrations, and Blazor UI gates. The catalog of kebab-case flag keys, defaults, and parent dependencies lives in `FeatureFlagNames` and `FeatureFlagCatalog` (`src/Core/FeatureFlags/`).

## Flags

| Key (kebab-case) | Octopus Display Name | Wave | Default (code / `appsettings.json`) | Dependencies | Effect |
| --- | --- | --- | --- | --- | --- |
| `show-priority-badges` | Show Priority Badges | 1 (Cosmetic & read-only) | `true` | None | When enabled, High-priority work orders show a High badge on the search list and board. Stays on in tdd, uat and prod. |
| `early-access-banner` | Early Access Banner | 1 (Cosmetic & read-only) | `false` | None | Shows the early-access status banner on the work order search page. |
| `dark-mode` | Dark Mode | 1 (Cosmetic & read-only) | `true` | None | Gates the header dark-mode toggle button and Settings Appearance dark-mode switch. |
| `board-view` | Board View | 1 (Cosmetic & read-only) | `true` | None | Gates the Table/Board view toggle and Kanban board on Work Order Search. |
| `work-order-print` | Work Order Print | 1 (Cosmetic & read-only) | `true` | None | Gates the Print link on Work Order Manage and the `/workorder/print/{Number}` route. |
| `status-history` | Status History | 1 (Cosmetic & read-only) | `true` | None | Gates the status change history timeline on Work Order Manage and `WorkOrderStatusHistoryQuery`. |
| `sla-health-card` | SLA Health Card | 1 (Cosmetic & read-only) | `true` | None | Gates the sidebar SLA health card and `SlaHealthQuery`. |
| `reports` | Reports | 1 (Cosmetic & read-only) | `true` | None | Gates the Reports nav link, `/reports` route, and `WorkOrderReportsQuery`. |
| `notifications-panel` | Notifications Panel | 1 (Cosmetic & read-only) | `true` | None | Gates the header notifications bell/panel and `NotificationsPanelQuery`. |
| `global-search` | Global Search | 1 (Cosmetic & read-only) | `true` | None | Gates the header global search input and keyboard shortcut. |
| `building-management` | Building Management | 2 (Operational) | `false` (`true` in Development) | None | Gates Buildings & Rooms: nav link, `/admin/buildings`, `BuildingRoomSummaryQuery`, and `WorkOrderBuildingsQuery`. The work-order building text stays. |
| `vendor-management` | Vendor Management | 2 (Operational) | `false` (`true` in Development) | None | Gates `VendorsQuery` and `CreateVendorCommand`: Vendors section on Teams & Vendors, and MCP `list-vendors` / `create-vendor`. Teams and waiting-on-vendor stay available. |
| `team-management` | Team Management | 2 (Operational) | `true` | None | Gates Teams & Workload management on Teams & Vendors (plus `/admin/teams` nav link when both team and vendor flags are off), `TeamsQuery`, `CreateTeamCommand`, `EmployeeWorkLoadSummaryQuery`, `EmployeeWorkLoadQuery`, and MCP `list-teams` / `create-team`. |
| `waiting-on-vendor` | Waiting on Vendor | 2 (Operational) | `true` | None | Gates the Waiting on Vendor filter switch, bulk status option, manage state buttons, and `InProgressToWaitingOnVendorCommand`, `WaitingOnVendorToInProgressCommand`, `WaitingOnVendorToCancelledCommand`. |
| `saved-search-views` | Saved Search Views | 2 (Operational) | `true` | None | Gates the Saved views menu on Work Order Search and `SavedSearchViewsQuery`, `SaveSearchViewCommand`, `DeleteSearchViewCommand`. |
| `bulk-actions` | Bulk Actions | 2 (Operational) | `true` | None | Gates multi-row selection checkboxes, selection counter, bulk action bar on Work Order Search, and `WorkOrdersByNumbersQuery`. |
| `work-order-attachments` | Work Order Attachments | 2 (Operational) | `true` | None | Gates attachment lists on Manage and Print, `WorkOrderAttachmentsQuery`, `AddAttachmentMetadataCommand`, `RemoveAttachmentCommand`, and MCP `list-work-order-attachments`. |
| `csv-export` | CSV Export | 2 (Operational) | `true` | None | Gates CSV export buttons on Work Order Search, Bulk Actions, and Reports. |
| `bulk-import` | Bulk Import | 2 (Operational) | `true` | None | Gates `POST /api/work-orders/bulk-import` and `/api/v1.0/work-orders/bulk-import` via `FeatureFlagActionFilter`. |
| `dated-work-orders` | Dated Work Orders | 2 (Operational) | `true` | None | Gates `CreateDatedWorkOrdersCommand` and MCP `create-dated-work-orders`. |
| `voice-dictation` | Voice Dictation | 2 (Operational) | `true` | None | Gates microphone voice-dictation buttons and recognition initialization on Work Order Manage. |
| `speech-read-aloud` | Speech Read Aloud | 2 (Operational) | `true` | None | Gates speaker read-aloud buttons on Work Order Manage. |
| `ai-assistant` | AI Assistant | 3 (AI) | `true` | None | Parent AI flag. Gates the AI Assistant nav link, header/footer Help links, `/ai-agent` route, `ApplicationChatQuery`, and all Wave 3 AI child flags. |
| `work-order-chat` | Work Order Chat | 3 (AI) | `true` | `ai-assistant` | Gates the per-work-order AI chat panel on Work Order Manage and `WorkOrderChatQuery`. |
| `work-order-auto-reformat` | Work Order Auto Reformat | 3 (AI) | `true` | `ai-assistant` | Gates background draft work-order reformatting in `AutoReformatAgentService` and `ReformatWorkOrderCommand`. |
| `ai-bot-worker` | AI Bot Worker | 3 (AI) | `true` | `ai-assistant` | Gates `AiBotWorkOrderSaga` automated processing on assigned work orders in the Worker host. |
| `ai-translation` | AI Translation | 3 (AI) | `true` | `ai-assistant` | Gates LLM translation in `TranslationService` for read-aloud speech synthesis (returns original text when disabled). |

To add a flag, add a kebab-case constant to `FeatureFlagNames` and register its `FeatureFlagDefinition` (default and any parent dependencies) in `FeatureFlagCatalog`. New flags default to `true` in code so existing `tdd`, `uat`, and `prod` deployments do not change behavior until Octopus turns a flag off for a new minimal tenant or rollout cohort.

## Where values come from

`RuntimeFeatureFlagEvaluator` (`src/DataAccess/FeatureFlags/`) answers every evaluation:

1. **Parent dependencies.** Every parent flag in `FeatureFlagCatalog.GetAllRequiredFlags(key)` must evaluate to `true` first; if any parent is `false`, the child flag evaluates to `false`.
2. **Octopus Feature Flags through OpenFeature.** Used when `Octopus:FeatureFlags:ClientIdentifier` has a value (environment variable `Octopus__FeatureFlags__ClientIdentifier`, injected from `Octopus.FeatureFlags.ClientIdentifier` — never commit or print a real value). The evaluator tries the kebab-case key (`building-management`), then the compact lowercase legacy slug (`buildingmanagement`), then PascalCase (`BuildingManagement`); first match wins.
3. **The `FeatureFlags` configuration section**, e.g. `FeatureFlags:building-management` (or legacy `FeatureFlags:BuildingManagement`). Highest-precedence configuration provider wins across alias keys. Any non-boolean string counts as `false`.
4. **Catalog code default (`FeatureFlagCatalog.GetDefault`).** Existing flags keep their established defaults (`show-priority-badges` = `true`; `building-management`, `vendor-management`, `early-access-banner` = `false`); unknown flags fail closed (`false`).

## Enforcing a flag

- **MediatR requests:** put `[RequiresFeature(FeatureFlagNames.X)]` on the request record. `FeatureFlagBehavior<TRequest, TResponse>` (`src/UI.Shared/FeatureFlagBehavior.cs`) rejects disabled flags (and disabled parent dependencies) with `FeatureDisabledException` (403 `application/problem+json` on `SingleApiController`, tool error on MCP via `FeatureDisabledToolFilter`).
- **MVC API controllers / actions:** put `[RequiresFeature(FeatureFlagNames.X)]` on the controller or action. `FeatureFlagActionFilter` (`src/UI/Api/FeatureFlagActionFilter.cs`) rejects disabled flags with 403 `application/problem+json` (`title`: `"Feature disabled"`, `feature` extension).

## Reading flags

`FeatureFlagsQuery` (`src/Core/Queries/FeatureFlagsQuery.cs`) returns `FeatureFlagsResult` with every catalog key and its runtime value.

- **Blazor WASM / UI:** inject `IFeatureFlags` (`BusFeatureFlags`), which fetches `FeatureFlagsQuery(userName)` from the server once per scope (and reloads automatically on sign-in/sign-out) and enforces dependencies plus catalog defaults on fallback.
- **HTTP:** `GET /api/features/flags` (and `/api/v1.0/features/flags`) returns the JSON map `{ "<flag-key>": bool, ... }`. `GET /api/diagnostics` returns the same map under `featureFlags`. Both use the `ApiSlidingWindow` rate limit and API-key middleware when enabled.
