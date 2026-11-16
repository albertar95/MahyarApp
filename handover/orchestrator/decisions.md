# Decisions – MahyarApp

## Project rules
- PR1: .NET 8, C# nullable enabled, UTF-8 with BOM, CRLF line endings.
- PR2: Business-rule comments cite use-case IDs (e.g. `// UC-21`).
- PR3: Aggregates: private ctor, static factory, state changes via methods raising domain events.
- PR4: Never add InternalsVisibleTo for Mahyar.Application (finding #11). Tests project may get it only if decided (F4).
- PR5: Sub-agents write to the cloud copy; the orchestrator reviews, backs up and copies to E:\ only after approval of each overwritten user file.

## D-IDs
- D1: Mode Auto, scope B (plan + task files). User: "اوکی انجام بده" accepting recommendations.
- D2: Handover finding #4 refuted (UC-48..54 exist). No code change for R3.
- D3: Validation of C# tasks is static (files exist, grep checks) inside the cloud; real build/test is run by the user at each checkpoint (no SDK available).
- D4: Domain/test tasks that depend on another task's code go in a later launch, since no runnable VALIDATION exists for C# here.

- D5: User accepted all recommendations Q1-Q5 ("همه موارد پیشنهاد خودت قبول") and approved sprint 1 incl. edits to sln, ReadingPlan.cs, ReadingEvents.cs, ReadingGoalAndProgress.cs, Mahyar.Domain.csproj (after backup). F1-F7 confirmed.
- D6: Domain .cs files are UTF-8 BOM + LF on disk (not CRLF as old handover said); sln and csproj are BOM + CRLF. New files follow their neighbours.
- D7: check_dispatch placeholder hits on C# generics / XML literals reviewed as false positives (launch 1A, 1B).

- D8: Sprint 2 gets 7 tasks (one over the 6 limit) because T17 is a 5-line fix sharing an existing launch; user may move it to sprint 3.
- D9: User: "اسپرینت 2 رو انجام بده" — sprint 2 plan approved as shown, incl. F8 option A and edits to Entities.txt, ReadingSession.cs, ReadingSessionTests.cs after backup. Sprint 1 build/test result not yet received (risk noted).
- F8 (confirmed by D9): ReadingSession.Complete rule: completedAtUtc must be >= StartedAtUtc, else ArgumentException "A session cannot complete before it started." (found by T04 F2, verified at ReadingSession.cs:78-93).

- D10: T07 check compared CRLF text with LF text (my bug, Type B); check fixed, T07 accepted. T07 question answered from brief: "├── Surah" change was "if needed"; not needed.
- D11: Minor fix by orchestrator in ADR-001 (3 phrases): IQuranStructure now exists (T08 ran in parallel).
- D12: T08 blocked on Q1/Q2 (gaps in F9, Type B); its files stay in the cloud copy only until answered.

## F-IDs pending (sprint 2 defaults, confirm at checkpoint)
- F9: ReadingScheduleService design: ctor(IQuranStructure); Generate(goal, startDate) needs Deadline, slots = Daily each day / Weekly every 7 days from startDate to Deadline inclusive, Custom -> NotSupportedException; verses split evenly (first r slots get one extra); invalid target verse numbers -> ArgumentException; Recalculate(goal, progress, fromDate) schedules verses after progress.CurrentPosition. Verse counts come from IQuranStructure (implemented later in Persistence/seed).
- F10: Application layer uses plain handler interfaces, no MediatR (commercial licence since v13).
- F11: Personal-data use cases numbered UC-55 Export My Data, UC-56 Delete My Account, written as Proposed; legal regime (Iran PDPL draft vs GDPR) left as an open question.
- F12: Hosting choice (ADR-003) left open for the owner.

## F-IDs (confirmed by D5)
- F1: Test stack = xUnit + built-in Assert (no FluentAssertions: v8+ is commercially licensed). Test project `Tests/Mahyar.Domain.Tests`.
- F2: ReadingPlan: Pause only from Active, Resume only from Paused; new events ReadingPlanPaused, ReadingPlanResumed. (Q1)
- F3: Add ReadingPlan.Cancel() from Active or Paused, event ReadingPlanCancelled; Cancelled is terminal. (Q2)
- F4: Tests reach internals of Surah via `InternalsVisibleTo("Mahyar.Domain.Tests")` only. (Q3)
- F5: Goal invariant: deadline (if set) must be later than plan StartDate, checked in ReadingPlan.Create/UpdateGoal; ReadingGoal.Create rejects undefined frequency. (Q4)
- F6: M2 stack: EF Core 8 + SQL Server, ASP.NET Core Minimal API, ASP.NET Core Identity + JWT in Infrastructure. (Q5)
- F7: Entities.txt is updated to match code (Juz/Hizb/Page/Ruku as value objects).

## Waiting on user
See checkpoint message Q1–Q5.

## Calibration log
(none yet)
