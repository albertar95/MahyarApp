# Ledger – MahyarApp (Orchestrator v6.8)

## Original goal (verbatim)
"فایل handover رو بخون و اسپرینت های بعدی رو بساز" — scope chosen: B (plan + task files), mode Auto.

## Sources
- handover/handover.md, handover/roadmap.md, handover/findings.md (2026-10-30, not Orchestrator format)
- outputs/T00/usecases.tsv, outputs/T00/facts.md (extraction, verified by spot check)

## Requirements
| ID | Requirement | Source |
|---|---|---|
| R1 | Domain builds and has an xUnit test project in the sln Test folder | roadmap.md items 1-2 |
| R2 | ReadingPlan pause/resume emit events and have status guards | findings #7, #8; roadmap item 3 |
| R3 | UC-48/UC-52 references resolved | roadmap item 4. **Refuted as a problem:** Usecase.txt:2081 "UC-48 — Import Quranic Content", :2248 "UC-52 — Update Content". Only handover docs need correcting. |
| R4 | MVP use-case list frozen | roadmap item 6. T00: 36 MVP rows (30 "MVP", 5 "MVP / Internal", 1 "MVP / V1+") |
| R5 | ReadingScheduleService + ReadingGoal invariants | roadmap item 7, finding #9; UC-21 Usecase.txt:916 "Generated schedule must not contain invalid Quranic ranges." |
| R6 | ADRs: persistence, auth, hosting/API style, solution layout | roadmap item 8 |
| R7 | AI citation spec | roadmap item 9 (user-owned content) |
| R8 | Content licensing list | roadmap item 10 (user-owned content) |
| R9 | Walking skeleton UC-01 through API to DB | milestone M2 |
| R10 | Entities.txt vs StructuralNumbers drift | finding #12 |
| R11 (implied) | Personal-data rights (export / delete account) | finding #18; T00: no such UC exists |

## Constraints
- .NET 8, C#, DDD; UTF-8 with BOM, CRLF; UC-ID comments kept (handover §4).
- No InternalsVisibleTo for Application (finding #11).

## Tools check
| Tool | Needed for | Action needed |
|---|---|---|
| .NET SDK | build/test validation | Not in cloud workspace, no shell on user PC → **user runs `dotnet build` / `dotnet test` at each checkpoint** |
| git on user PC | commit/push | User does it |
Available: sub-agents (Haiku/Sonnet with effort), file staging/commit to E:\Dev\projects\MahyarApp, Python for checks.

## Open questions
See decisions.md "Waiting on user" (Q1–Q5).
