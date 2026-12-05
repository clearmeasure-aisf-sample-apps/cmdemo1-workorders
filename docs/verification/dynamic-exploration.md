# Dynamic exploration (crawler) acceptance test

A breadth-first Playwright crawl of the signed-in web app that fails on **runtime errors no scripted
test looks for**: HTTP 5xx responses, `console.error` messages, unhandled page errors
(`window.onerror`), and a visible `#blazor-error-ui` banner. Scripted acceptance tests only exercise
the paths they were written for; the crawler follows every same-origin link the app itself renders,
so a route that no scripted test visits (or a lazy-rendered region) is still checked for crashes.

## What it does

- `src/AcceptanceTests/App/DynamicExplorationTests.cs` — one test,
  `Crawl_AsLoggedInUser_Should_FindNoRuntimeErrors`: signs in via `LoginAsCurrentUser`, runs the
  crawler, asserts **zero issues** (failure message lists each issue) and **at least 5 visited pages**.
- `src/AcceptanceTests/App/ExplorationCrawler.cs` — internal BFS crawler:
  - starts at `/`, follows `<a href>` values rendered inside `#app`,
  - strips query strings and fragments, skips `/logout`, `/_framework`, `mailto:` and external hosts,
  - waits for the Blazor render (loading spinner gone or error UI shown) before reading links —
    the document `load` event fires before the WASM app renders anything,
  - records per page: 5xx `Response` events, `Console` messages of type `error`, `PageError` events,
    and visibility of `#blazor-error-ui`.
- `src/AcceptanceTests/App/ExplorationIssue.cs` — the `(Url, Kind, Detail)` issue record.
- Benign, exactly-matching console messages may be added to `IgnoredConsoleMessages` in the crawler
  with a comment explaining why. **5xx responses and a visible `#blazor-error-ui` are never ignored.**

## Limits

- **No form submission, no clicking**: only links (`<a href>`) are followed. Routes reachable only
  through buttons, selects or typed input are not crawled (the dynamic depth of the app is limited
  to link navigation).
- **At most 40 pages, max link depth 3** from `/`. Deeper or less-linked routes are not visited.
- Each page load is a full document load (Blazor WASM re-starts per page), so the crawl is slower
  than scripted navigation.
- Console errors are matched by exact message text; a reworded message reappears as a finding.

## How to run

```
cd src
dotnet build ChurchBulletin.sln -c Release
dotnet test AcceptanceTests -c Release --no-build --filter "FullyQualifiedName~DynamicExploration"
```

The test uses the same `ServerFixture` as all app acceptance tests (SQLite mode by default for local
runs, headless Chromium).

## Results (this branch, Linux, SQLite, headless Chromium)

- Pages visited: **8** (/, work order search, manage, teams & vendors, buildings, reports,
  application chat, settings — everything the signed-in shell links to within depth 3).
- Issues found: **0** (no 5xx, no console errors, no unhandled page errors, no visible
  `#blazor-error-ui` on any visited page).

## Bugs found

None. Every issue this test reports must be reproduced on the unmodified app before being called a
bug (the crawler only reads the app; it changes nothing).

## Findings / hardening

- The static `index.html` ships a hidden `#blazor-error-ui` block that contains `<a href="">`
  (Reload link). Any link crawler or `a[href]` selector must scope to `#app` and wait for the Blazor
  render (spinner gone) — the `load` event fires while the page still shows only the loading
  spinner, and the error UI's anchors are present in the DOM from the start.
