# Verification — Usability

Usability verification for the work-order lifecycle (create draft → assign → begin → complete)
and search, targeting the Manage and Search pages.

| File | Contents |
|---|---|
| [`usability/test-plan.md`](usability/test-plan.md) | Goals, 5 participant profiles, 5 tasks with success criteria and time targets, moderator script, think-aloud instructions, metrics, consent note |
| [`usability/sus-questionnaire.md`](usability/sus-questionnaire.md) | Standard 10-item SUS, 1–5 scale, scoring formula and interpretation bands |
| [`usability/heuristic-review.md`](usability/heuristic-review.md) | Nielsen's 10 heuristics applied to the Manage and Search markup, with file:line references and severity 0–4 |

## Running a 60-minute session

| Time | Activity |
|---|---|
| 0–5 min | Welcome, read the **consent note** (recording only with written consent). |
| 5–8 min | Context + free exploration warm-up (unscripted). |
| 8–23 min | **Tasks T1–T5** — read each task verbatim once, then stay silent; prompt only with "keep thinking out loud" / "please continue". Mark Complete / Partial / Failed and time each task. |
| 23–28 min | **Debrief** — easiest/hardest part, what to change first, status-clarity question, confidence 1–5. |
| 28–33 min | **SUS** — administer the 10 statements, one at a time. |
| 33–45 min | Score SUS (formula in `sus-questionnaire.md`), tabulate task success / time / errors. |
| 45–60 min | Cross-code observations against `heuristic-review.md`; tag any new findings with the same severity scale. |

Deliverables per session: SUS score, task scorecard, error list, friction notes from the
think-aloud. Run at least one session per participant profile; aggregate SUS across sessions
for the release decision (pass bar ≥ 70, target ≥ 80).
