# MahyarApp – Roadmap

Based on the phase plan in `Documentations/01-Phase0/0.roadmap/Roadmap.txt` and the current state in `handover.md`.

## Status by phase

| # | Phase | Status | Evidence in repo |
|---|---|---|---|
| 0 | Vision, Mission, Research | Done | `01-Phase0/` (vision, mission, personas, core values, product principles) |
| 1 | Business Analysis | Done | `02-Phase1/` (competitor analysis, value proposition, BMC) |
| 2 | Domain Analysis (DDD) | Done, needs refresh | `03-Phase2/` (event storming, bounded contexts, entities, domain model). Entities doc and code have drift (see findings #12). |
| 3 | System Analysis | Partly done | `04-Phase3/1.usecases/Usecase.txt` defines UC-01 to UC-47. UC-48+ are referenced in code but missing. |
| 4 | Software Architecture | Not started | No ADRs or architecture docs |
| 5 | UI/UX Design | Not started | None |
| 6 | Database Design | Not started | None (no persistence project) |
| 7 | API Design | Not started | None (no Api project) |
| 8 | Development | In progress | Domain layer only (24 files). Application, Infrastructure, Api not started. |
| 9 | Testing | Not started | No test project |
| 10 | Deployment | Not started | None |
| 11 | Monitoring | Not started | None |
| 12 | Growth | Not started | None |

## Next steps (ordered)

### Immediate (this week)
1. Build `Mahyar.Domain` and fix any compile issues. Record the result.
2. Create `Mahyar.Domain.Tests` (xUnit) and add it to the sln under the Test folder.
3. Fix findings #7 and #8 (ReadingPlan pause/resume events and status guards), with tests.
4. Resolve UC-48 / UC-52 references: either write those use cases or remove the references from `Surah.cs`.
5. Confirm the integration branch and push `home`.

### Short term (next 2–4 weeks)
6. Close Phase 3 for the MVP: confirm which use cases are `Priority: MVP` and freeze that list.
7. Write the missing domain pieces for MVP reading: `ReadingScheduleService`, and a `ReadingGoal` that enforces its own invariants (finding #9).
8. Write Phase 4 architecture decision records (ADRs) for:
   - Persistence (EF Core / SQL Server, or other)
   - Auth provider (UC-04)
   - Hosting and API style
   - Solution layout (Domain / Application / Infrastructure / Api)
9. Decide the AI assistant scope and citation rules (finding #14) as a written spec before any AI code.
10. Document licensing and approval for translation and Tafsir sources (finding #15).

### Medium term (1–3 months)
11. Application layer for MVP reading use cases (UC-01 to UC-11), one vertical slice at a time, each with tests.
12. Infrastructure: persistence context, repositories, migrations, and seed data for Quran text from an approved source.
13. Phase 5 UI/UX: reader screen, Persian/Arabic RTL typography, distraction-free mode. Start with a clickable prototype.
14. Phase 6–7: database schema and API contract for the MVP slices.

### Later
15. Bookmarks and notes (UC-12 to UC-20), then reading plans UI (UC-21 to UC-25).
16. Memorization, learning journeys and search (semantic search needs its own spike).
17. Phases 9–12: test automation, deployment pipeline, monitoring, growth features.

## Milestones

- **M1 – Domain green:** domain builds, tests pass, MVP use cases frozen. (Items 1–6)
- **M2 – Walking skeleton:** one use case (UC-01 Register) runs end to end through API to database. (Items 8, 11, 12, 7)
- **M3 – MVP reader:** UC-05 to UC-11 usable from the UI on mobile and web.
- **M4 – Beta:** bookmarks, notes and reading plans; monitoring in place.

## Risks

- AI content in a religious context without a validated citation model (high impact).
- Scope breadth from the bounded-context map. Hold to MVP until M3.
- Unconfirmed content licences for translation and Tafsir.
