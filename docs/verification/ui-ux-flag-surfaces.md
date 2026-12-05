# UI/UX verification: feature-flag surfaces (axe)

`src/AcceptanceTests/App/AccessibilityAxeFlagSurfaceTests.cs` sweeps axe over the feature-flag UI
surfaces that the page-load route scans (`AccessibilityAxeTests` + `AccessibilityAxeRoutes`) never
see. Route scans load each route once and scan the DOM; a surface that only exists **after an
interaction** (a bell click, typed search text, a selected row, a status change through the UI) or
**because of a query-string view** (board view via `?View=Board`) is absent from
that DOM, so route-level scans cannot catch its serious/critical violations.

One case per surface, each scanned in **light and dark** (theme set via the
`churchbulletin-theme` localStorage init script, `data-theme` asserted after navigation), failing
on serious/critical axe violations. Violation collection is shared with the route scans through
`AxeSeriousOrCritical.Collect`. Test methods stay branch-free: per-surface data seeding and
reachability steps live in `Func<Task>`/`Func<Task<string>>` dictionaries keyed by surface name.

## Surfaces

| Surface key | How it is reached | Flag |
|---|---|---|
| `board-view` | `/workorder/search?View=Board&Q=<tag>` — Kanban board rendered | `board-view` |
| `notifications-panel` | click header bell (`MainLayout.Elements.NotificationsButton`), `.notifications-panel` visible | `notifications-panel` |
| `global-search` | focus `GlobalSearchBox.Elements.GlobalSearchInput`, type 2 chars (`wo`); the box shows the input + `Ctrl K` hint, no results dropdown exists | `global-search` |
| `saved-search-views` | click `WorkOrderSearch.Elements.SavedViewsButton`, `#saved-views-menu` unhidden | `saved-search-views` |
| `bulk-actions` | check `RowCheckbox<Number>` on the seeded row, `WorkOrderBulkActionBar.Elements.BulkActionBar` visible | `bulk-actions` |
| `work-order-chat` | open prepared draft, assign it through the UI, reopen manage edit; `WorkOrderChat.Elements.WorkOrderChatTooltip` panel visible (needs an assigned work order; no LLM round-trip) | `work-order-chat` |
| `status-history` | same assign flow; `WorkOrderManage.Elements.StatusHistoryRow` visible. The Draft→Assigned row is recorded only by the UI state command — direct seeding (test-support) does not write `WorkOrderStatusChange` rows | `status-history` |

Data is seeded per case through the API-backed `AcceptanceObjectMother` (test-support, SQL
fallback), keyed by the test tag; each theme scan seeds its own work orders so the two scans are
independent.

## How to run

Linux, SQLite mode (the ServerFixture reads `ConnectionStrings__SqlConnectionString` from the test
host configuration; a `Data Source=` value switches the server it starts to SQLite and skips the
Worker, which needs SqlServerTransport):

```bash
export ConnectionStrings__SqlConnectionString="Data Source=/tmp/churchbulletin-acceptance.db"
cd src
dotnet build ChurchBulletin.sln -c Release
dotnet test AcceptanceTests -c Release --no-build --filter "FullyQualifiedName~AccessibilityAxeFlagSurface"
```

## Bugs found (both reproduced on master)

Reproduced by running this test with `src/UI.Shared` reverted to origin/master (`git stash push -u -- src/UI.Shared`, rebuild, run), then re-applying the fixes:

1. **Status history table headers are near-invisible in dark theme.** Bootstrap 5.1 sets `.table { color: #212529 }`; on the dark card that is 1.06:1 (axe: "foreground color: #212529, background color: #151f33 ... Expected contrast ratio of 4.5:1"). Master fails `status-history` and `work-order-chat` (same manage page) with 9 serious `color-contrast` nodes (`th:nth-child(1..5)`, ...). Fix: `src/UI.Shared/Components/WorkOrderStatusHistory.razor.css` sets the table text to `var(--color-text)`.
2. **Muted assignee text on a selected search row fails contrast in light theme.** Master fails `bulk-actions` with `light /workorder/search?Q=<tag> color-contrast serious .assignee > .muted-cell`. Fix: `WorkOrderSearch.razor.css` uses `var(--muted-on-page)` for muted cells in a selected row.

With the fixes: 7 surfaces x 2 themes, 0 serious/critical violations (two consecutive box runs).

## Findings

- The early-access banner is not covered: it is a server-only flag, and the acceptance suite shares one server process, so turning it on for this test would turn it on for every acceptance test.
- One master run also failed `notifications-panel` after 42 s, and it passed on the next master run: treat that as a timing flake, not a finding about the panel.

## Results

Linux box, SQLite, headless Chromium: 7 surfaces x 2 themes, 0 serious/critical violations with the fixes; 3 surfaces fail on master as listed above.
