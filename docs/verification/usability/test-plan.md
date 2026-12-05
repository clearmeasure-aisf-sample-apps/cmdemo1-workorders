# Usability Test Plan — Work Order Lifecycle & Search

Moderated, think-aloud usability testing of the Work Order Manage and Work Order Search pages
(`src/UI.Shared/Pages/WorkOrderManage.razor`, `src/UI.Shared/Pages/WorkOrderSearch.razor`).

## Goals

1. Validate that the create → assign → begin → complete lifecycle is discoverable and understandable without training.
2. Measure how efficiently users find work orders through search and filters.
3. Identify wording, layout, and state-transition confusion in the manage page (status pill, command buttons,
   required fields).
4. Produce a SUS score per session for a baseline of overall usability.

## Participant profiles (5)

| # | Profile | Background | What they bring |
|---|---|---|---|
| P1 | Church staff (office) | Regularly files maintenance requests, low technical skill | Familiar with "broken light"-style tasks, unfamiliar with work-order statuses |
| P2 | Volunteer | Helps with church upkeep part-time, uses the app rarely | Knows what rooms/areas exist, unsure who to assign to |
| P3 | Facilities lead | Responsible for completing work orders daily, power user | Expects speed, bulk actions, overdue triage |
| P4 | Admin | Manages users and assigns work, comfortable with software | Focus on assignment, filters, and status visibility |
| P5 | First-time user | Never used the system, no church role yet | Pure discovery test; no prior context |

Recruit at least one participant per profile per session round (minimum 5 sessions, up to 10).

## Tasks

Each task has a success criterion and a time target. Tasks are run in order; a task is scored
Complete / Partial (assisted) / Failed.

| # | Task | Success criterion | Time target |
|---|---|---|---|
| T1 | Create a work order for a broken light in room 101 and assign it to a fulfiller | New work order exists with Title, Description, Room "101", an assignee selected, and status moved off the initial draft state via the command buttons | 3 min |
| T2 | Find all work orders currently assigned to you and identify which one is overdue | "Assigned to me" switch on; user names the overdue item (or states none exist) using the Overdue only toggle or due-date column | 2 min |
| T3 | Begin (start) an assigned work order and add a risk note | Status advances from Assigned to In Progress; text entered in the Risks field; change visible in the status pill / history | 2 min |
| T4 | Complete a work order (and, if prompted, shelve one instead) | Status reaches Completed; Completed Date visible; if a Shelve reason field appears, the participant understands why | 2 min |
| T5 | Search for work orders in a specific building with a given status, sort by due date, then clear all filters | Correct filters set (building + status), results sorted by due date, "Active: None" shown after clear | 3 min |

## Moderator script

1. **Welcome (5 min).** Introduce yourself. Read the consent note (below). Set expectations: "You
   are the one being tested, not me. There are no right or wrong answers. I need to hear your
   thoughts as you go."
2. **Context (3 min).** "This is a work order system for church maintenance. You can file a work
   order for something broken, assign it to someone, and track it until it is done. Please explore
   the navigation on the left."
3. **Warm-up (3 min).** "Before the tasks, click around wherever you like. Tell me what you think
   this site is for." (Unscripted; note first impressions.)
4. **Tasks T1–T5 (≤15 min).** Read each task verbatim once, then stop talking. Prompt only with:
   - "Can you tell me what you are thinking right now?" (silence > 20 s)
   - "Please continue." (participant stuck)
   - Never give the answer or point at the screen. If a task fails after two prompts, mark it
     Failed and move on.
5. **Debrief (5 min).**
   - "What was the easiest part? The hardest?"
   - "What would you change first?"
   - "How clear was it when a work order changed status?"
   - "On a scale of 1–5, how confident are you that you could do this task again tomorrow?"
6. **SUS (5 min).** Administer the 10-item System Usability Scale, one statement at a time,
   1–5 scale (see `sus-questionnaire.md`).

## Think-aloud instructions (read to participant)

> "While you work, say everything that comes to mind. What you are looking at, what you think it
> does, what you are about to click and why, and what you expect to happen. If you get stuck,
> say so out loud — do not wait for me to ask. If you want to stop talking, just tell me and I
> will stop prompting. I cannot help you with the task; I am only taking notes."

## Metrics

| Metric | Definition | Source |
|---|---|---|
| Task success rate | % of tasks Complete (Partial = 0.5, Failed = 0) per task and overall | Moderator scoring sheet |
| Time on task | Seconds from task read-aloud to completion (or failure) | Stopwatch; record per task |
| Errors | Count of wrong clicks, wrong filter selections, abandoned fields, and recovery actions | Note-taking, tagged per task |
| Think-aloud friction notes | Verbalized confusion, misreadings, workarounds | Transcript, coded post-session |
| SUS score | 0–100 per participant | `sus-questionnaire.md` |

Target: ≥ 90% task success across profiles; median time on task under the targets above;
mean SUS ≥ 80 ("excellent") by end of iteration.

## Consent note

Sessions may be note-taken without consent (notes only). **Audio/video recording requires explicit
written consent at the start of the session; if the participant declines, the moderator takes
written notes only.** Participants may pause or stop at any time, and their notes may be
reviewed/deleted on request. No personal data beyond role (e.g. "facilities lead") is recorded
with the results.
