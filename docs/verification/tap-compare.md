# TAP Compare (Traffic-Aware Playbook / Response Compare)

## What it is

TAP COMPARE is a read-only equivalence check. It sends the **same** read-only HTTP
requests to a **baseline** instance and a **candidate** instance of the same build and
diffs the responses, ignoring volatile fields (trace ids, timestamps, generated
identifiers). If two instances of the *same* build return identical (after normalisation)
responses for the same inputs, the read surface is deterministic and reproducible.

The tooling lives in `scripts/tapcompare/`:

| File | Purpose |
|---|---|
| `requests.json` | The 8 read-only requests (2 GETs + 6 `WebServicemeMessage`-envelope POSTs). |
| `Compare-ApiResponses.ps1` | Sends each request to both URLs, parses + normalises, diffs, prints one `MATCH`/`DIFF` line per request, exits 1 on any DIFF. |
| `Start-TapComparePair.ps1` | Starts two local `UI.Server` instances on `127.0.0.1:5101`/`:5102` (same Release build, separate SQLite DBs), seeds identical data via `/api/test-support`, runs the compare, stops both by PID, and exits with the compare exit code. |

## The request set

`requests.json` holds 8 read-only requests:

1. `GET /api/ping`
2. `GET /api/work-orders/status-counts`
3. `POST /api/blazor-wasm-single-api` — `EmployeeGetAllQuery` (full directory)
4. `POST /api/blazor-wasm-single-api` — `EmployeeGetAllQuery` (paged: `Skip=3, Take=50`)
5. `POST /api/blazor-wasm-single-api` — `WorkOrderSpecificationQuery` (all)
6. `POST /api/blazor-wasm-single-api` — `WorkOrderSpecificationQuery` (`OpenOnly=true`)
7. `POST /api/blazor-wasm-single-api` — `WorkOrderSpecificationQuery` (`OrderByDueDate`, descending)
8. `POST /api/blazor-wasm-single-api` — `WorkOrderSpecificationQuery` (`SearchText="tap"`)

The POSTs use the `WebServiceMessage` envelope (`src/Core/Messaging/WebServiceMessage.cs`):
`{ "Body": "<json>", "TypeName": "<FullName>, ClearMeasure.Bootcamp.Core" }`, handled by
`src/UI/Server/Controllers/SingleApiController.cs`. `EmployeeGetAllQuery` is a class with
`Skip`/`Take`; `WorkOrderSpecificationQuery` is a record with the search filter properties
(see `src/Core/Queries/`).

## Ignore list

Volatile fields are removed **recursively** before comparison:

- Exact (case-insensitive) names: `traceId`, `timestamp`, `generatedAt`.
- Any property whose **original** name ends in `Date` or `At` (case-sensitive, so `Format` or
  `Seat` are not ignored; only the exact-name list is case-insensitive).
- **GUIDs are normalized to `<guid-N>` by order of first appearance in each response** (each
  response gets its own fresh numbering; the same GUID maps to the same placeholder within a
  response), unless `-KeepGuids` is passed. Seeded rows get random GUIDs, so without this
  normalization two instances of the same build could never match, while placeholders keep the
  structural property that the same entity referenced twice keeps the same placeholder.
- **Test-support user names are normalized via `-VolatilePatterns`** (default
  `'^(test_[A-Za-z0-9-]+_)[0-9a-f]{8}$'`, replaced with `${1}<rand>`, i.e. the random part
  becomes `<rand>`). Why: `/api/test-support` appends a random 8-hex suffix to every seeded
  user name, so each instance reports different user names for the same logical seed
  (e.g. `test_tap-e5_e43ab764` vs `test_tap-e5_4c41c0bf`); without this normalization every
  seeded-employee/creator field would diff.
- **Nested JSON strings are parsed first**: the `WebServiceMessage` envelope carries its
  payload in the `Body` field as a JSON *string*; the compare parses that string so the
  ignore rules apply inside the envelope (otherwise every POST would diff on the opaque
  `Body` blob).

The response is canonicalised by re-serialising the parsed JSON (sorted keys, compact,
depth 50) and comparing the canonical strings. On a DIFF the first differing JSON path is
reported (e.g. `Body/[0]/Id`).

## How to compare master vs a PR build (two worktrees, two ports)

1. Build both worktrees in Release: `dotnet build src/ChurchBulletin.sln -c Release`.
2. Run the master instance on `5101`, the PR instance on `5102`. Two ways:
   - **Same-build sanity check**: `pwsh -NoProfile -File scripts/tapcompare/Start-TapComparePair.ps1`
     (starts two instances of the *current* worktree's build, seeds both identically,
     compares, cleans up).
   - **Cross-build**: start one `UI.Server` per worktree on the two ports (same SQLite-mode
     env as `src/AcceptanceTests/ServerFixture.cs`: `ASPNETCORE_ENVIRONMENT=Development`,
     `ConnectionStrings__SqlConnectionString="Data Source=..."`,
     `ApiKeyAuthentication__Enabled=false`, `DISABLE_AUTO_CANCEL_AGENT=true`,
     `TestSupport__Enabled=true`, `TestSupport__Secret=<guid>`), seed identical data into
     each via `/api/test-support`, then run
     `pwsh -NoProfile -File scripts/tapcompare/Compare-ApiResponses.ps1 -BaselineUrl http://127.0.0.1:5101 -CandidateUrl http://127.0.0.1:5102`.
3. Read the `MATCH`/`DIFF` lines. Exit 0 = all match; exit 1 = at least one DIFF.

`Compare-ApiResponses.ps1` accepts `-BaselineUrl`, `-CandidateUrl`, `-RequestsFile`
(default `requests.json` beside the script), `-IgnorePaths` (default `traceId,
timestamp, generatedAt`; `*Date`/`*At` endings are always ignored), `-KeepGuids`
(disables the `<guid-N>` placeholder normalization) and `-VolatilePatterns` (regexes for
per-instance volatile strings, default the test-support user-name suffix pattern; see the
ignore-list section).

## Results (local run, 2026-12-03)

- Run 1 (raw responses): 2 GET requests MATCH; all 6 single-API POSTs DIFF on random GUIDs (Id, Creator.Id).
- Run 2 (GUIDs normalized): the 6 POSTs still DIFF, now on test-support user names with a random 8-hex suffix (e.g. `test_tap-e5_e43ab764` vs `test_tap-e5_4c41c0bf`).
- Run 3 (GUIDs and volatile user names normalized): all 8 requests MATCH (Ping, WorkOrderStatusCounts, EmployeeGetAllQuery, EmployeeGetAllQueryPage2, WorkOrderSpecificationQueryAll, WorkOrderSpecificationQueryOpenOnly, WorkOrderSpecificationQueryDueDateOrder, WorkOrderSpecificationQuerySearch); exit 0.
- Conclusion: no bug. Two instances of the same build return the same results once seeding randomness is normalized. Ordering was stable in every response, including DueDateOrder.

## Findings

1. **Seeded rows get random GUIDs, so raw responses from two instances never match; IDs
   are normalized before comparing.** Each `UI.Server` instance generates its own
   `System.Guid` for `Employee.Id` and `WorkOrder.Id`, so raw responses from two
   instances seeded with identical data never match; the compare therefore normalizes
   GUIDs to `<guid-N>` placeholders before comparing (see the ignore-list section
   above). The read API does not promise stable or comparable IDs across instances.
2. **The `WebServiceMessage` envelope wraps the payload as a JSON string.** Without parsing
   the inner `Body` string, every POST would diff on the entire opaque `Body` blob, giving
   no useful path. The compare parses nested JSON strings so ignore rules apply inside the
   envelope and the diff path points at the real field (`Body/[0]/Id`).
3. **Read-only GET surfaces are deterministic.** `GET /api/ping` and
   `GET /api/work-orders/status-counts` MATCH byte-for-byte (after normalisation) across
   the two instances — the count-based read surface is reproducible.

No BUG was identified: the diffs are fully explained by generated GUIDs, which the API
contract does not promise to be stable. No change to `src/` was required.

## Reproducing a DIFF against the original code (bug-claim rule)

Because the diffs reduce to generated `Id` GUIDs (a property the API does not contractually
fix), there is no code change to reproduce against `origin/master`; the non-determinism is
inherent to `Guid.NewGuid()` at entity creation and reproduces on any build, including the
original. It is therefore classified as a **finding**, not a bug.

## Where it runs
Nightly and on demand, in the `Tap compare` job of **Verification (extended)** (`.github/workflows/verification-extended.yml`). The job builds UI.Server in Release and runs `scripts/tapcompare/Start-TapComparePair.ps1`. It also runs on pull requests that change that workflow. It is never a required pull-request check.
