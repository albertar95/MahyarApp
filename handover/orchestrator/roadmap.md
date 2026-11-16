# Sprint roadmap – MahyarApp (v1.0, draft for approval)

Step format: ID | Goal | Depends on | Outputs | Scores | Level | Policy

## M1 – Domain green

### Sprint 1 – DONE pending your build/test — Tests and Reading domain fixes (cost: Medium, 2 launches, all Haiku Medium)
Launch 1A:
- T01 | Create xUnit test project and add to sln Test folder | – | Tests/Mahyar.Domain.Tests/Mahyar.Domain.Tests.csproj; MahyarApp.sln (MAY MODIFY) | R1 S0 C1 V1 I2 = 5 | Haiku Medium | Ask-first (edits user's sln)
- T02 | ReadingPlan status rules + Pause/Resume/Cancel events (F2, F3) + deadline-after-StartDate check in Create/UpdateGoal (F5) | – | ReadingPlan.cs, ReadingEvents.cs (MAY MODIFY) | R1 S1 C1 V1 I1 = 5 | Haiku Medium | Ask-first (changes domain contract)
- T03 | ReadingGoal.Create validation (F5: defined frequency, non-null target) | – | ReadingGoalAndProgress.cs (MAY MODIFY) | R1 S1 C0 V1 I1 = 4 | Haiku Medium | Ask-first
Launch 1B (after 1A is reviewed and you have built it):
- T04 | Tests: ReadingPlan, ReadingSession, ReadingGoal | T01-T03 | Tests/.../Reading/*.cs | R1 S0 C1 V1 I0 = 3 | Haiku Medium | Flag-and-continue
- T05 | Tests: User, Surah (+ InternalsVisibleTo, F4) | T01 | Tests/.../Identity, QuranContent; Mahyar.Domain.csproj (MAY MODIFY) | R1 S0 C1 V1 I0 = 3 | Haiku Medium | Flag-and-continue
Checkpoint: you run `dotnet test` and paste the result.

### Sprint 2 – Close M1, start Phase 4 (cost: Medium, 3 launches; 7 tasks — T17 shares the Haiku Low launch, D8)
- T06 | MVP scope freeze doc (36 UCs) | T00 | Documentations/04-Phase3/2.mvp/MvpScope.txt | R0 S0 C1 V0 I1 = 2 | Haiku Low | Flag-and-continue
- T07 | Entities.txt drift fix (F7) | – | Entities.txt (MAY MODIFY) | R0 S1 C0 V1 I0 = 2 | Haiku Low | Ask-first (user doc)
- T08 | ReadingScheduleService domain service + tests (UC-21, UC-22) | Sprint 1 | Reading/Services/ReadingScheduleService.cs + tests | R2 S1 C1 V1 I1 = 6 | Haiku Medium | Ask-first (schedule rules)
- T09 | ADR-001 persistence, ADR-002 auth (F6) | – | Documentations/05-Phase4/ADR-001..002.txt | R2 S1 C1 V2 I2 = 8 | Sonnet Medium | Ask-first (interface for M2)
- T10 | ADR-003 API style/hosting, ADR-004 solution layout | – | ADR-003..004.txt | R2 S1 C1 V2 I2 = 8 | Sonnet Medium | Ask-first
- T17 | ReadingSession.Complete rejects completedAtUtc earlier than StartedAtUtc (+ test) — found by T04 | Sprint 1 | ReadingSession.cs (MAY MODIFY), ReadingSessionTests.cs (MAY MODIFY) | R1 S0 C0 V1 I0 = 2 | Haiku Low | Ask-first (domain contract)
- T11 | Personal-data use cases (export, delete account) | – | Documentations/04-Phase3/1.usecases/PersonalData.txt | R1 S1 C1 V2 I1 = 6 | Sonnet Medium | Ask-first (personal data)

## M2 – Walking skeleton (UC-01 Register User), tentative until ADRs approved

### Sprint 3 (cost: Medium-High, ~4 launches)
- T12 | Application: RegisterUser command + handler, IUserRepository, IUnitOfWork | ADR-004 | Applications/Mahyar.Application/... | Haiku Medium | Ask-first, independent reviewer (pattern for all slices)
- T13 | Persistence: EF Core DbContext, User mapping, repository | ADR-001, T12 | new Mahyar.Persistence project | Sonnet Medium (data integrity) | Ask-first
- T14 | Api: POST /users minimal API | T12, T13 | new Mahyar.Api project | Haiku Medium | Flag-and-continue
- T15 | Application tests for RegisterUser | T12 | Tests/Mahyar.Application.Tests | Haiku Medium | Flag-and-continue
- T16 | Add new projects to sln + initial migration instructions | T12-T14 | MahyarApp.sln (MAY MODIFY) | Haiku Low | Ask-first

## Later (outline, planned at the sprint 3 checkpoint)
- Sprint 4: UC-48 Quran import pipeline (admin) + seed data from an approved source; UC-05..07 read side.
- Sprint 5: Reading plans application slice UC-21..25.
- Sprint 6: Bookmarks & notes UC-12..19.
- User-owned documents (not dispatched): AI citation spec (R7), content licensing list (R8).
