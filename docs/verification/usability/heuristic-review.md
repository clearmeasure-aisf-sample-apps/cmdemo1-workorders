# Heuristic Review — Work Order Manage & Search

Nielsen's 10 heuristics applied to `src/UI.Shared/Pages/WorkOrderManage.razor` (Manage) and
`src/UI.Shared/Pages/WorkOrderSearch.razor` (Search), with `src/UI.Shared/MainLayout.razor`
context. Severity: 0 = no problem, 1 = cosmetic, 2 = minor, 3 = moderate, 4 = major.
Every item is an **OBSERVATION** from the markup unless the exact markup that breaks the
heuristic is cited.

## 1. Visibility of system status

- **Manage** — Status is shown as a pill in the page header (`WorkOrderManage.razor:16-21`)
  with a visually-hidden reinforcement (`:19`); good. OBSERVATION: the command buttons
  (`:223-228`) are disabled while `_isSubmitting`, but there is no inline "saving…" indicator
  next to the specific button clicked — users may re-click or assume nothing happened. Severity **2**.
- **Search** — Results count uses `aria-live="polite"` (`WorkOrderSearch.razor:80`) and bulk
  outcomes are announced (`:145`). OBSERVATION: no loading/progress state is visible in the
  markup while filtered results are being fetched; the results section simply re-renders.
  Severity **1**.

## 2. Match between system and the real world

- **Manage** — Required fields are marked with `*` and the header says "Fields marked with *
  are required" (`WorkOrderManage.razor:7-9`); good. OBSERVATION: the field labelled
  "Risks" (`:105`) is bound to the `Instructions` property (`:107`); the label and the
  underlying property disagree, which can confuse users searching for "instructions" vs
  "risks". Severity **2**.
- **Search** — Subtitle "Find, triage and track maintenance requests across all church
  facilities" (`WorkOrderSearch.razor:11-12`) matches the domain well. OBSERVATION: none
  found. Severity **0**.

## 3. User control and freedom

- **Search** — Active filters render as removable chips (`WorkOrderSearch.razor:45-51`) and a
  "None" state is shown when clear; good. OBSERVATION: the "Assigned to me" and "Overdue
  only" switches (`:56-63`) are not represented in the chip row as far as the markup shows,
  so a user clearing chips may not realize those switches are still on. Severity **2**.
- **Manage** — Read-only state shows an explicit message ("This work order is read-only for
  you at this time", `WorkOrderManage.razor:204`), which explains the loss of control. Good.
  Severity **0**.

## 4. Consistency and standards

- **Manage** — OBSERVATION: the "Room" field is a single-line `InputText` on the same page
  where "Description" and "Risks" are textareas (`:140` vs `:90`, `:107`); the room field's
  control type is inconsistent with its siblings and with the maxlength constant name
  `RoomNumberEntryMaxLength`, suggesting a multi-line entry may have been intended. Severity **1**.
- **Search** — OBSERVATION: the header "New Work Order" action is a primary button
  (`WorkOrderSearch.razor:25-28`), while "Export CSV" is secondary (`:18-22`); consistent with
  the btn-app conventions elsewhere. Severity **0**.

## 5. Error prevention

- **Manage** — `DataAnnotationsValidator` + `ValidationSummary` are present
  (`WorkOrderManage.razor:38-39`), and character-remaining counters warn at the limit
  (`:79-82`, `:96-99`). Good. OBSERVATION: the Shelve reason field is required only when
  `CommandButtons.ShowsShelveReason` is true (`:208-220`) and the required marker appears only
  in that branch; a user who has filled it in previously may not notice it is now required.
  Severity **1**.
- **Search** — Export button is disabled when there are no results (`WorkOrderSearch.razor:19`).
  Good. Severity **0**.

## 6. Recognition rather than recall

- **Manage** — Created/Assigned/Completed dates are shown inline (`:147-166`), reducing
  recall. OBSERVATION: the assignee dropdown (`:51-59`) has no search/autocomplete in the
  markup; a volunteer profile with many users must scroll and recall names. Severity **2**.
- **Search** — Saved views (`:23-25`, gated by `saved-search-views`) aid recall of common
  filter combinations. Good. OBSERVATION: none found. Severity **0**.

## 7. Flexibility and efficiency of use

- **Search** — Sort select (`:82-87`), table/board switch (`:91-100`), bulk actions bar
  (`:127-135`) give power-user paths. Good. OBSERVATION: no visible keyboard shortcuts or
  accelerator hints in the page markup (the header global search box may have its own).
  Severity **1**.
- **Manage** — Command buttons (`:223-228`) provide one-click transitions; good. OBSERVATION:
  there is no "Save draft" / "Save without status change" affordance visible in the markup —
  all submits are status transitions, which may block users who want to save partial detail.
  Severity **3**.

## 8. Aesthetic and minimalist design

- **Manage** — The page stacks a large form grid, a read-only info block, optional chat,
  attachments, and status history in one `token-card` (`:41-199`). OBSERVATION: first-time
  users see AI chat and attachment sections (when flags are on) before the status history,
  which can dilute focus from the core lifecycle actions at the bottom. Severity **2**.
- **Search** — Summary cards, filters, chips, switches, and results tools are all above the
  results table (`:14-103`). OBSERVATION: none found. Severity **0**.

## 9. Help users recognize, diagnose, and recover from errors

- **Manage** — `ValidationSummary` (`:39`) plus per-field `ValidationMessage` for Due Date
  (`:174`); Shelve errors use `role="alert"` (`:218`). Good. OBSERVATION: error text for
  required Title/Description comes only from the summary at the top of the form, not inline
  next to the field (no per-field `ValidationMessage` for Title/Description in the markup).
  Severity **2**.
- **Search** — Empty-results state explains what to do ("Try adjusting your filters or create
  a new work order", `WorkOrderSearch.razor:107-112`). Good. Severity **0**.

## 10. Help and documentation

- **Manage** — The header subtitle explains required fields (`:7-9`). OBSERVATION: there is
  no context help (tooltip or link) explaining the status transitions (Draft → Assigned → In
  Progress → Completed) anywhere in the manage page markup; the "Help" link in the header
  (`MainLayout.razor:26-30`) points to the AI agent, not task-specific guidance. Severity **2**.
- **Search** — The subtitle doubles as a hint (`:11-12`) and the header tooltip says "Search
  every work order". OBSERVATION: filter semantics (e.g. what "Waiting on vendor" means) have
  no visible tooltips in the page markup. Severity **1**.

## Summary

| Severity | Count |
|---|---|
| 4 (major) | 0 |
| 3 (moderate) | 1 (H7 Manage: no save-without-transition) |
| 2 (minor) | 7 (H1 Manage, H2 Manage, H3 Search, H6 Manage, H8 Manage, H9 Manage, H10 Manage) |
| 1 (cosmetic) | 5 (H1 Search, H4 Manage, H5 Manage, H7 Search, H10 Search) |
| 0 (fine) | rest |

Top candidates for validation in the moderated sessions (see `test-plan.md`): H7 Manage
(save-draft expectation), H6 Manage (assignee list length), H1 Manage (submit feedback),
H3 Search (switch-vs-chip clearing confusion).
