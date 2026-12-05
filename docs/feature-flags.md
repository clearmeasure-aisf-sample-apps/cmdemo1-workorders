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
| `ab-assign-picker` | A/B Assign Picker | 5 (Verification) | `false` | None | A/B experiment on the `WorkOrderManage` assignee picker: bucketed users get variant B (fulfil-capable employees ordered by open workload, first marked "suggested"), everyone else gets variant A (the legacy picker). Logs `ExperimentExposure` / `ExperimentConversion` events. |
| `chaos-fault-injection` | Chaos Fault Injection | 5 (Verification) | `false` | None | Chaos fault injection middleware (`ChaosFaultInjectionMiddleware`): when on, requests carrying the `X-Chaos-Fault` header inject latency, error, or db faults. Never enabled in `appsettings*.json`; default off everywhere. No Octopus Feature Flags entry exists yet, so every environment uses the code default (off). |
| `rum-beacon` | RUM Beacon | 5 (Verification) | `false` | None | `POST /_rum` beacon endpoint and the browser RUM script. |

> **Note:** No Octopus Feature Flags entry exists for `ab-assign-picker` yet, so every environment uses the code default (**off**). Until an Octopus flag (or a `FeatureFlags` configuration entry) is created, the picker always renders variant A.

> **Note:** No Octopus Feature Flags entry exists for `rum-beacon` yet, so every environment uses the code default (**off**).

## Core always-on surface (unflagged)

Core capabilities remain always on regardless of tenant flags: authentication/login, `/_healthcheck` & diagnostics/telemetry probes, home Dashboard status counts, core work-order create/edit/assign/begin/complete/cancel/shelve lifecycle, core work-order search & filters, and employee directory lookups.

## Minimal new-tenant baseline

To start a new tenant deployment with minimal capabilities and progressively roll out Waves 1 -> 2 -> 3 -> 4 -> 5, configure all 33 keys to `false` in Octopus Feature Flags (or via the `FeatureFlags` configuration section):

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
    "status-counts-api": false,
    "ab-assign-picker": false,
    "chaos-fault-injection": false,
    "rum-beacon": false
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

## Targeting a user (per-user flags, UAT)

**Evaluation context.** Every server-side evaluation sends this OpenFeature evaluation context to Octopus (`RuntimeFeatureFlagEvaluator`):

| Context entry | Value | Used by |
| --- | --- | --- |
| Targeting key | the signed-in username, exactly as stored (for example `board-view`; lowercase, never altered) | Octopus rule condition **Percentage**, by targeting keys |
| Attribute `username` | the same username string | Octopus rule condition **Context attribute** (`username`, one of / not one of) |

With no user (background services, anonymous callers), the context has no targeting key and no `username` attribute, so a **one of** condition does not match.

**Where the user comes from.** The login page is a username picker without a password, so the identity is the picked username:

- The Blazor client sends it on every remoting call in the `X-Feature-Flag-User` header (URL-encoded; `PublisherGateway`).
- On the server, `HttpRequestFeatureFlagUser` (`IFeatureFlagUserAccessor`) reads the header for the current request, and `RuntimeFeatureFlagEvaluator` uses it whenever the caller passes no user. That covers the bus (`FeatureFlagBehavior`), API filter, gRPC, MCP, WebSockets and `ServerRealtimeBus`.
- `FeatureFlagsQuery(UserName)` and `IFeatureFlagEvaluator.IsEnabledAsync(flag, userName)` take precedence over the header.
- Background services and the worker have no HTTP request, so they evaluate without a user.
- Nothing is cached per user: the evaluator is a singleton with no result cache, `BusFeatureFlags` caches per client scope and resets on sign-in or sign-out, and `/api/features/flags` is not output-cached.
- Feature flags are not an authorization boundary. The header is as trusted as the username picker; never gate security on a flag.

**Flag users.** `DemoEmployeeSeeder` (`src/IntegrationTests/DemoData/`) adds one employee per catalog flag, derived from `FeatureFlagCatalog.All`, so a new flag gets its user automatically. User name is the flag key, display name is `Flag` plus the title-cased key (the login list shows it in capitals), email is `<key>@feature-flags.example.com`, roles are Facility Lead and Fulfillment (can create and fulfill work orders), and there is no password.

**Octopus setup for UAT (all flags off, each flag on for its own user).** An environment whose switch is off returns `false` for everyone, whatever its rules say, so per-user targeting needs the switch on with a rule:

1. On each flag, add the `uat` environment and switch it **on**.
2. Add one rule with one condition: **Context attribute**, attribute `username`, **one of**, the values from the last column below.
3. Leave no other rule on `uat`. The flag is then on only for those users and off for everyone else.

A child flag also needs its parent on for that user, so the `ai-assistant` rule lists the four AI users too. Every other flag lists only its own user.

| Flag key = user name | Display name in the login list | `username` one of |
| --- | --- | --- |
| `show-priority-badges` | Flag Show Priority Badges | `show-priority-badges` |
| `building-management` | Flag Building Management | `building-management` |
| `vendor-management` | Flag Vendor Management | `vendor-management` |
| `early-access-banner` | Flag Early Access Banner | `early-access-banner` |
| `dark-mode` | Flag Dark Mode | `dark-mode` |
| `board-view` | Flag Board View | `board-view` |
| `work-order-print` | Flag Work Order Print | `work-order-print` |
| `status-history` | Flag Status History | `status-history` |
| `sla-health-card` | Flag Sla Health Card | `sla-health-card` |
| `reports` | Flag Reports | `reports` |
| `notifications-panel` | Flag Notifications Panel | `notifications-panel` |
| `global-search` | Flag Global Search | `global-search` |
| `team-management` | Flag Team Management | `team-management` |
| `waiting-on-vendor` | Flag Waiting On Vendor | `waiting-on-vendor` |
| `saved-search-views` | Flag Saved Search Views | `saved-search-views` |
| `bulk-actions` | Flag Bulk Actions | `bulk-actions` |
| `work-order-attachments` | Flag Work Order Attachments | `work-order-attachments` |
| `csv-export` | Flag Csv Export | `csv-export` |
| `bulk-import` | Flag Bulk Import | `bulk-import` |
| `dated-work-orders` | Flag Dated Work Orders | `dated-work-orders` |
| `voice-dictation` | Flag Voice Dictation | `voice-dictation` |
| `speech-read-aloud` | Flag Speech Read Aloud | `speech-read-aloud` |
| `ai-assistant` | Flag Ai Assistant | `ai-assistant`, `work-order-chat`, `work-order-auto-reformat`, `ai-bot-worker`, `ai-translation` |
| `work-order-chat` | Flag Work Order Chat | `work-order-chat` |
| `work-order-auto-reformat` | Flag Work Order Auto Reformat | `work-order-auto-reformat` |
| `ai-bot-worker` | Flag Ai Bot Worker | `ai-bot-worker` |
| `ai-translation` | Flag Ai Translation | `ai-translation` |
| `mcp-server` | Flag Mcp Server | `mcp-server` |
| `grpc-api` | Flag Grpc Api | `grpc-api` |
| `realtime-notifications` | Flag Realtime Notifications | `realtime-notifications` |
| `api-tools` | Flag Api Tools | `api-tools` |
| `status-counts-api` | Flag Status Counts Api | `status-counts-api` |
| `ab-assign-picker` | Flag Ab Assign Picker | `ab-assign-picker` |
| `chaos-fault-injection` | Flag Chaos Fault Injection | `chaos-fault-injection` |
| `rum-beacon` | Flag Rum Beacon | `rum-beacon` |

**Sample users reach UAT** through the deployment step "Seed demo employees", which runs `DemoEmployeeSeeder.SeedDemoEmployees` against the environment database after each deploy. It only inserts: existing users and links are untouched.

**Sign in as a flag user.** Open the UAT site, go to `/login`, choose the user in **Select Church Member** (for example `FLAG BOARD VIEW`), and select **Enter the Portal**. The page loads that user's flags on sign-in; sign out and pick another user to switch.

## Phased rollout demo in tdd (`EarlyAccessBanner`, #1637)

Octopus [phased rollouts](https://octopus.com/docs/feature-flags/phased-rollouts) and a [rollout group](https://octopus.com/docs/feature-flags/rollout-groups) on one flag, shown with two seeded users and no new image.

**Live setup** (cmdemo1-ui, `Projects-981`, space `Spaces-355`):

- Flag `EarlyAccessBanner`, slug `earlyaccessbanner`, default off, in the rollout group **Early access**.
- The `tdd` environment is switched on, with three manual phases (no date or delay triggers). Octopus only lets a phase be on when the phases before it are on.
  1. **Lovejoy**, on: context attribute `username` is one of `tlovejoy`.
  2. **Wider**, off: 10% by targeting key.
  3. **Everyone**, off: 100% by targeting key.
- `uat` uses the per-user pattern above (`early-access-banner`). `prod` has no row, so it gets the flag default (off).

**Demo**

1. Sign in to tdd as Timothy Lovejoy with the **Log in as Timothy Lovejoy** shortcut and open Work Order Search. The banner "Early access: you are seeing a feature that is not yet available to everyone." is shown. The client's `FeatureFlagsQuery` carries `UserName: "tlovejoy"`.
2. Sign out, then sign in as Groundskeeper Willie (`gwillie`). The banner is hidden.
3. In Octopus, open the flag, then **tdd**. Turn on **Wider**, then **Everyone**, and save. Within about a minute, reload Work Order Search as `gwillie`: the banner is shown.
4. Turn **Everyone** off, then **Wider** off, and save. `gwillie` loses the banner and Lovejoy keeps it.

This was verified on Dec 5 2026 at 12:53 AM CT (all phases on: both users see the banner) and 12:55 AM CT (phase 1 only: Lovejoy yes, `gwillie` no).

The tdd login list loads the first 1,000 employees by last name, and tdd has more employees than that, so `gwillie` may be missing from the list. When he is, sign in the way the acceptance harness does: set local storage `bootcamp.userSession.username` to `gwillie` and reload.

Unit tests cover phase 1 (Lovejoy on, Willie off) and the widened phase: `RuntimeFeatureFlagEvaluatorUserTargetingTests` and `WorkOrderSearchEarlyAccessBannerTests`. The ensure script in cmdemo1-system does not yet manage this flag's group and phases (cmdemo1-system#956). Until it does, never run it with `-ResetDefaults` against `EarlyAccessBanner`.
