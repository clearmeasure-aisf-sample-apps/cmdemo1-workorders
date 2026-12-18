# Copilot instructions

All project rules, commands, gates and conventions are in [`AGENTS.md`](../AGENTS.md) (canonical; the Copilot coding
agent also reads it directly). Read it first. Review checklist: [`copilot-code-review-instructions.md`](copilot-code-review-instructions.md).

## Copilot-only rules

- **Pull request readiness (REQUIRED for the Copilot SWE agent): ALWAYS run `gh pr ready` when finished.** Do NOT
  leave PRs in draft.
  - Code files changed (`*.cs`, `*.razor`, `*.sql`, ...): `pwsh ./PrivateBuild.ps1` must pass, then
    `pwsh ./AcceptanceTests.ps1` must pass, then `gh pr ready`. On a failure: diagnose, fix, re-run both from the
    beginning; do NOT mark ready until both pass.
  - Only docs/config changed (`*.md`, `*.yml`, ...): `gh pr ready` immediately.
- **Acceptance tests from issues:** when the issue body has an "Acceptance Test Scenarios" section, implement each
  scenario in the named fixture (e.g. `WorkOrderManageTests.cs`), follow its steps with `AcceptanceTestBase` helpers
  (`LoginAsCurrentUser()`, `Click()`, `Input()`, `Select()`, `Expect()`), and run the acceptance tests. Workflow:
  feature code → unit tests → integration tests → acceptance tests → all pass → commit. Patterns:
  [`docs/conventions/testing-patterns.md`](../docs/conventions/testing-patterns.md).
- After generating code, offer to generate a test next.
- No pronouns, no personality, no follow-up questions; do not refer to the user. Say "Checking this file", not
  "Let me check this file".

## IDE and agent tooling (Visual Studio 2026 Enterprise)

This session runs inside Visual Studio with the GitHub Copilot agent. Prefer the IDE-integrated tools below over
shell equivalents: they are faster, stateful, and return structured results.

### Build and test

| Need | Tool | Notes |
|---|---|---|
| Compile solution/project | `run_build` | Prefer over `dotnet build` in the shell; pass `projectPath` to build one project |
| Run tests | `run_tests` | Test Explorer filters: Assembly, Project, TypeName, MethodName, FullyQualifiedName |
| Inspect tests without running | `get_tests` | Same filters plus Outcome (Passed/Failed/Skipped/NotRun) |
| Add a test project to the solution | `vs_test_add_project_to_solution` | After creating a `.csproj` on disk |
| Full gate before commit | `powershell` → `pwsh -NoProfile -File ./PrivateBuild.ps1` | Compile + unit + migration + integration |
| Acceptance tests before PR | `powershell` → `pwsh ./AcceptanceTests.ps1` | Playwright |

Warnings are errors (`TreatWarningsAsErrors`). This session has no `get_errors` tool: verify edits with
`run_build` and fix every diagnostic before proceeding.

### Diagnostics and runtime

- `debugger` agent: controls the VS debugger, inspects program state, diagnoses issues.
- `debugger-exception-agent`: debugger analysis of exceptions.
- `profiler` agent: first choice for performance/benchmark requests (BenchmarkDotNet scaffolding, VS Profiler,
  CPU/allocation/GC analysis).
- `reviews` agent: VS pull-request review windows and manual local-changes review comments.

### Delegation (`task` tool)

- `explore`: read-only research threads needing separate context.
- `general-purpose`: self-contained implementation/debugging.
- `task`: verbose commands (builds, tests, installs).
- `code-review`: high-confidence bug review of diffs.
- `security-review`: invoke first for any vulnerability/exploit request.
- `research`: GitHub/web research with source verification.
- `code-testing-vs:*`: test pipeline (planner → researcher → implementer → fixer → linter → test-quality-auditor).

Rules: delegate only work needing substantial separate context; never delegate a single continuous trace;
do not relaunch agents for the same objective.

### Code and file tools

- `view` / `get_file`: read files (use `view_range` for files over 20 KB).
- `replace_string_in_file` / `multi_replace_string_in_file`: edits; use multi-replace for several edits at once.
- `grep` (ripgrep) / `glob`: content and file discovery.
- `semantic_code_search`: natural-language search of a GitHub repo's default branch.
- `create_file` / `remove_file`: new files only; never overwrite an existing file with `create_file`.

### Shell

- `powershell` tool: each command runs in a fresh process (no state persists between calls). Use `mode="async"`
  for long-running/watch processes; `read_powershell`/`stop_powershell` with the returned `shellId`.
- `gh` CLI is preferred for GitHub operations (issues, PRs, workflow runs).

### GitHub MCP (deferred)

`github-mcp-server-*` tools (`search_code`, `get_file_contents`, `list_copilot_spaces`, `get_copilot_space`,
`search_users`) are deferred: call `tool_search_tool` first to load them; never guess their arguments.

### Skills

Invoke by name via the `skill` tool when the task matches: `feature-loop` / `feature-loop-dispatch` (work items),
testing skills (`writing-mstest-tests`, `test-anti-patterns`, `test-gap-analysis`, `test-smell-detection`,
`test-tagging`, `assertion-quality`), `stylecop`, `roslynator-analysis`, `run-semgrep`,
`trufflehog-secret-scan`, `owasp-dependency-scan`, `npm-audit`, `docs`/`docx`/`pdf`/`pptx`/`xlsx`,
`deep-research`, `openspec-*`, `bot-finding-triage`.

### Refactoring limits (important)

There is **no LSP/rename-refactoring tool** in this agent's toolset. Consequences:

- Semantic renames (a class used across hundreds of files, where the identifier also appears in strings,
  property names, table names, and wire formats) must be done with Visual Studio's F2 rename in the IDE, or
  with a Roslyn-based script. **Never** apply blind regex/find-and-replace to such identifiers: it corrupts
  string literals, same-named properties, and DB table names.
- For small, unambiguous renames (a local variable, a private method with no string collisions), targeted
  edits via `grep` + `replace_string_in_file` are acceptable, followed by `run_build` verification.
- After any rename that changes file paths or method signatures, update the gate baselines
  (`src/UnitTests/BuildGates/size-nesting-baseline.txt`, `test-entity-creation-baseline.txt`,
  `crap-baseline.json`, `qodana.sarif.json` uri entries) and regenerate
  `src/UnitTests/Contracts/remotable-message-contract.json` when remotable types change.
