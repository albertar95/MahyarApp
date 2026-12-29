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

## Session 2026-11-16 (GitHub, branch orchestrator/sprint-3-4)
- D13: User: "همه سوالا پیشنهاد خودت شروع کن" — accepted all recommendations: (1) work on new branch orchestrator/sprint-3-4 + PR to master; (2) GitHub Actions build+test workflow added (.github/workflows/build.yml) — CI is now the runnable VALIDATION for C# (replaces D3 user builds); (3) T08 Q1/Q2 answered as F14/F15; (4) F9-F12 and ADR-001..004 proposals confirmed, incl. compensation in UC-01, separate IdentityDbContext, Uc01RegisterUser naming, 30-day grace, proposed security numbers; (5) sprint 4 builds the UC-48 import pipeline with a small test fixture only; real Quran data after the owner confirms a licence.
- D14: First CI run found 1 compile error from sprint 1 (ReadingSessionTests.cs:69 `Duration!.Value.Value`, ReadingDuration is a class). Minor fix by orchestrator (1 line). CI then green: 33/33 tests.
- D15: Orchestrator tool scripts are not in the synced skill folder; pre-dispatch and return checks done by hand plus /home/claude/orch/checks/static.py; write scope checked with `git status`. Git commits are the backups (PR5 replaced: sub-agents write into the clone; orchestrator commits after review).
- D16: Sprint 3 = T08, T12, T13, T19 (new: Infrastructure identity, needed by ADR-002 for UC-01), T15, T14 (absorbs T16: adds new projects to sln + migration instructions). Output folders count as one changed file each for the 3-file limit.
- F13 (default, confirm): ASP.NET Identity tables in schema "auth" (ADR-002 proposed "identity", which ADR-001 also proposed for the domain User); domain schemas stay identity/reading/quran. Avoids a migrations-history clash.
- F14 (=T08 Q1, confirmed by D13): Recalculate: Deadline null -> same ArgumentException as Generate; fromDate == Deadline allowed (one slot holds all remaining verses); fromDate > Deadline -> InvalidOperationException "The goal deadline has passed."
- F15 (=T08 Q2, confirmed by D13): Recalculate: current position before Target start -> schedule the whole target; at or after Target end -> empty list; inside -> verses strictly after it.
- F16 (default, confirm): Domain events are read from the change tracker by reflection over Entity<TId> (ADR-001 option "reflection fallback"); no Domain change.
- F17 (default, confirm): Application errors: ValidationException(code) : ArgumentException -> 400; ConflictException(code) : InvalidOperationException -> 409; NotFoundException(code) -> 404 (ADR-003 point 4).
- F18 (default, confirm): JWT/token service and login (UC-04) are not in sprint 3; Api registers no auth handler yet. Breached-password check deferred.
- D17: User (09:32): "سوالا همه به پیشنهاد خودت. 3 تا اسپرینت بعدی رو هم انجام بده" — approves T13 adding private EF Core constructors to User.cs and UserProfile.cs; asks to finish sprint 3 and run sprints 4, 5, 6 with recommended defaults. Stray reminder from T15's agent fired once ("unused") and is spent (one-shot); nothing left to delete.
- F19 (default, accepted with D17): Succeeded=false with Failure=null in UC-01 -> IdentityProviderUnavailableException.
- D18: CI builds every csproj and runs every Tests/*.csproj, so projects not yet in the sln are still compiled and tested.
- D19: T13 F1 accepted as a defect in my brief (Type B): the unit of work collects events from every tracked entity, not only Added/Modified/Deleted (UserProfileUpdated is raised on an Unchanged User). Minor fix by orchestrator in UnitOfWork.cs. T13 F2-F5 accepted (UserProfile own table per brief; converters via Create factories; dispatcher registered by the Api host).
- D20: T21 accepted with a minor fix (missing `using Mahyar.Application.QuranContent;` in 4 test files, found by CI). T21 agent again created a one-shot reminder ("unused", due 06:16Z) against the brief — reported to the user; it disables itself after firing. Pattern: Haiku general-purpose agents call scheduling tools despite the ban (3 of 7 launches).
- D21: User (10:29): "go" — accepts: (1) public Domain import service that only creates new Surahs (UC-48), corrections stay internal (UC-52); (2) UC-05..07 anonymous; (3) sprint 5 starts with UC-04 login + JWT, signing key from user-secrets/config, never in code; (4) sprint 6 builds the Personal Study domain first; (5) private EF Core constructors on Surah and Verse.
- F25 (default): no domain event for UC-48 in sprint 4 (no consumer); the import record (source, version, checksum, counts, time) is the audit trail.
- F26 (default): the "approved source" check of UC-48 is deferred until the owner names approved sources; the handler records the source name only.
- D22: T23's port files and two test files count as part of its use-case output (file-limit note). T22 and T23 ran in parallel against port signatures locked in both briefs; CI verified after both landed (green).
- F27 (default, confirm): QuranStructure returns 0 for an unknown surah (scoped cache per request); ADR-001 point 11 asks for a clear error before the first import. Effect today: scheduling before any import fails with "The target contains an invalid Quranic range." Proposed later fix: a dedicated "Quran content not imported" error in UC-21.
- D23: Sprint 4 done: T20-T25 accepted, CI green (Domain 56, Application 42, Persistence 14). Sprint 5 re-planned (roadmap v1.1): UC-04 login + JWT (T26 App, T27 Infra, T28 Api auth + UC-48 admin endpoint), ReadingProgressCalculator (T29), reading Application slices UC-21/22 (T30) and UC-23..25 (T31). Sprint 6: reading persistence + API, CI smoke test against SQL Server, Personal Study domain model; bookmark/note slices move to sprint 7.
- F28 (default): reading schedule not stored; computed on demand. F29: access tokens only, refresh tokens later. F30: one generic login failure (identity.invalid_credentials). F31: progress calculator rules (T29 brief). F32: "today" = UTC date. F33: completing a session linked to a completed/cancelled plan skips plan progress.
- D24: Sprint 5 done: T26-T31 + T28 accepted, CI green. T28 (Ask-first) asked 2 questions; answered by orchestrator as safest defaults F34 (missing/undefined revelationType -> 400 content.revelation_required) and F35 (201 without Location for imports). Api now needs Jwt:SigningKey from user-secrets to start (MIGRATIONS.md). T28 MAY MODIFY list exceeded 3 files (wiring task), accepted.
- D25: Sprint 6 launch 6A dispatched (T36 Personal Study domain, T33 reading endpoints) while waiting on the owner for EF constructors on ReadingPlan/ReadingSession (needed by T32).
- D26: Roadmap v2.0 (risk-first replan) written; planning rules P1-P7 and owner decisions OD1-OD10. Awaiting owner approval.
- D27: Owner (13:09) accepted roadmap v2.0 and all recommended owner decisions: OD1 yes (EF constructors on ReadingPlan/ReadingSession and the same marked pattern for later domain classes without asking); OD2 UC-55/UC-56 in MVP; OD3 local breached-password list, no external call; OD5 two-person content review; OD6 SQL Server Full-Text; OD7 in-app reminders first, push later; OD9 hosting decided later; OD10 client app as a separate project after sprint 8. OD4 (Quran/translation sources) and OD8 (recitation audio source): present options when their sprint comes. Owner asked to merge the branch to master.
- D28: Branch orchestrator/sprint-3-4 merged to master via PR at the owner's request (2026-11-16).

## Session 2026-11-16 (b) – sprint 6 rest, branch orchestrator/sprint-6
- D29: Resumed from handover; owner asked to run sprint 6. T32 split by the 3-file limit: T32a (EF ctors ReadingPlan/ReadingSession), T32c (EF ctors ReadingGoal/ReadingProgress/ReadingRange; ADR-001 point 4 maps them as owned types, so they need parameterless ctors), T32b (Reading persistence + DI, Sonnet Medium, Ask-first). T38 placed in Mahyar.Application.Tests/Architecture and reads csproj XML (ADR-004 point 6 places it there; that project may not reference the other layers). T32a/T32c moved Haiku Low -> Haiku Medium to share launch 6B with T38.
- D30: Launch plan: 6B Haiku Medium (T32a, T32c, T38); 6C Sonnet Medium (T32b, T39); 6D Haiku Medium (T34, T37 if decided); 6E Sonnet Medium (T35). 4 launches vs 3 planned (cost High): extra launch forced by the T32 split.
- D31: check_dispatch placeholder hits on C# generics and spec_check hits on apostrophes in 6C reviewed as false positives (as D7).
- F37 (default): tables reading.ReadingPlans and reading.ReadingSessions; owned-type default column names except FromSurah/FromVerse/ToSurah/ToVerse (ADR-001).
- F38 (default): plan/session Status stored as int (like Frequency, ADR-001 point 4).
- F39 (default): no FK from sessions to plans or to identity Users; indexes on UserId and ReadingPlanId.
- F40 (default): IReadingProgressQueries semantics (all plans by StartDate then id; with plan id: null if not the user's; CompletedSessions per scope; Status = enum name).
- F41 (default): no DbSet added to MahyarDbContext; repositories use Set<T>().
- D32: Owner (T37): generates the initial migrations locally with dotnet ef after T32 lands, and pushes; orchestrator then adds a CI check "no pending model changes". T37 leaves the sub-agent plan.
- D33: Launch 6B accepted (T32a, T32c, T38; validation re-run exit 0, write scope PASS). T32c F1 and T38 F1-F3 accepted (no outcome change).
- D34: T32b accepted (validation re-run exit 0, write scope PASS, mapping and F40 read model spot-checked). Flags F1-F3, F5, F7, F8 accepted. F6 (nullable id comparison) and F7 (owned VerseReference binding) to be proven by T34/T35. F4 -> F42.
- F42 (default): StartedAtUtc/CompletedAtUtc read back with DateTimeKind.Utc via a converter in ReadingSessionConfiguration (done in T34).
- D35: T39 accepted. Medium findings checked against cited lines: S2, S3, S4, S5 Verified; S1 Unverified (needs a parallel-login test). Fixes go to sprint 7 (roadmap). F2: ReadingProgressQueries had no independent reviewer; covered by T34/T35 tests.
- D36: CI found a missing using in T32b's ReadingVerseMapping.cs (HasColumnName). Minor fix by orchestrator (1 line). T32b counted as first-try fail at Sonnet Medium? No: Type A minor, fixed under the 5-line rule.
- D37: CI green after D36 (run 43845997173). Launches 6D (T34) and 6E (T35) dispatched in parallel; no shared files.
- D38: T34 accepted pending CI (validation re-run exit 0; F1-F4 accepted).
- D39: T35 accepted (CI run 43846971390: E2E 5 tests ran against the SQL Server service, app-start ValidateOnBuild test passed). F1-F9 accepted; F43-F46 as briefed. Sprint 6 done; PR could not be opened from the cloud session (no GitHub API token); owner opens it from the branch link.
- F43-F46 (defaults, confirm): separate Tests/Mahyar.Api.Tests not in sln; public partial Program; CI SQL Server service with a throwaway SA password; admin made through RoleManager in the E2E fixture.

## Session 2026-11-16 (c) – sprint 7, branch orchestrator/sprint-7 (stacked on orchestrator/sprint-6, not yet merged)
- D40: Owner (13:51): "اسپرینت هفت رو انجام بده", messages in Persian. Sprint 7 split: 7a = refresh tokens + logout + rate limiting + HTTPS/HSTS (S5) with tests; 7b = UC-02/03, UC-55/56, disabled-account clean-up job, breached-password list (OD3), T39 fixes S1-S3. F42-F46 stand as defaults (not objected).
- D41: Shared interface for refresh tokens locked in launch 7A (IRefreshTokenService, IssuedRefreshToken, RefreshTokenRotation, RefreshTokenFailure, RefreshAccessToken*, Logout*, extended Uc04LoginResult); T40, T42, T44 run in parallel against it (D22 precedent). Launch plan 7A Sonnet (T40, T42, T44), 7B Haiku (T41 App tests incl. Uc04 test update, T43 Infra tests), 7C Sonnet (T45 E2E). Push after 7C (CI red in between because Uc04 tests change in 7B).
- F47 refresh token in JSON bodies; F48 logout = revoke all user's refresh tokens, 204; F49 rate limit "identity" 10 per 60 s per IP on register/login/refresh, 429 identity.too_many_requests, configurable; F50 single refresh failure code identity.invalid_refresh_token (401); F52 HSTS + HTTPS redirection outside Development (S5); F53 auth.RefreshTokens table (hash only, family, sliding 30 d / absolute 90 d, concurrency stamp); F54 32-byte Base64Url tokens; F55 TimeProvider + RefreshTokenOptions.
- D42: check_dispatch placeholder hits in 7A (C# generics, "<...>") reviewed as false positives (D7).
- D44: 7A accepted: T40, T44 (validation exit 0, spot-checked), T42 after one question answered from source (D43: refreshed tokens carry the implicit "User" role like login, AuthenticationGateway.cs:14). Write scope PASS. 7B (Haiku: T41, T43) and 7C (Sonnet: T45) dispatched together; no shared files. T43 may add EF InMemory 8.0.11 to Infrastructure.Tests (test-only, same pinned package as Persistence.Tests).
- D45: 7B and 7C reviewed. T41 and T43 return.md files lacked the QUESTIONS key (format slip, Type A; content complete and no open questions, so accepted rather than re-run). T43 concurrency case untested on InMemory (F1, accepted; covered by code review only). T45 F1-F4 accepted.

## Session 2026-11-16 (d) – sprint 7b, branch orchestrator/sprint-7b (stacked on orchestrator/sprint-7)
- D46: Owner "go" (14:11) on the 7b questions: (1) A: UC-55/56 move out of 7b; (2) A: local list of the 10,000 most common passwords, no external call (source: SecLists Passwords/Common-Credentials/10k-most-common.txt, MIT licence, fetched by the orchestrator by git sparse checkout); (3) A: hosted clean-up service in the API, hourly, removes disabled accounts with no usable registration older than 24 h; (4) A: UC-01 compensation also removes the saved User, clean-up also removes the User of such an account; (5) A: UC-55/56 numbers accepted: grace 30 days, export link 7 days, 1 export per 24 h, account deletion needs the password again, reading plans/sessions deleted (not anonymised).
- D47 (needs owner approval with the 7b plan): the 6-task sprint limit and 3-file task limit split the rest of sprint 7 into 7b (UC-02, UC-03, API, S1, S2, common-password check), 7c (S3 + clean-up job, needs a CreatedAtUtc column on the identity account) and 7d (UC-55/56).
- F57 (default): UC-02/UC-03 do not change the time zone in 7b (neither use case names it; User.ChangeTimeZone stays unused).
- F58 (default): UC-02 and UC-03 are full replacements (PUT); Bio and AvatarUrl null clears them; validation stays in the Domain value objects.
- F59 (default): endpoints PUT /api/v1/users/me/profile and PUT /api/v1/users/me/preferences, authenticated, user id from the "sub" claim, 200 with the updated values.
- F60 (default): common-password check is case-insensitive on the trimmed password; failure code "PasswordTooCommon" ends as the existing identity.password_rejected (400).
- F61 (default): S1 fix = check the IdentityResult of AccessFailedAsync and retry up to 3 times with a fresh read on a concurrency failure; S2 fix = one dummy IPasswordHasher.VerifyHashedPassword when the account is missing, disabled or locked out.
- D48 (Type B, brief defect, orchestrator decision, no outcome change): T51 asked (Q1) which constructor DI uses; with two public constructors Microsoft DI picks CommonPasswordValidator(IEnumerable<string>) with an empty list, so the check would do nothing. Answer: option B, register with a factory services.AddScoped<IPasswordValidator<MahyarAccount>>(_ => new CommonPasswordValidator()) instead of AddPasswordValidator, and T50 adds a test that resolves the validators from a DI container built by AddMahyarInfrastructure-equivalent setup and rejects "1234567890". Brief tasks-L2.txt fixed. check_dispatch placeholder hits in 7b (C# generics, XML tags) reviewed as false positives (as D42).
- D49 (Type B, brief defect): review of T50 found the S1 retry re-reads the account with FindByIdAsync, which returns the same tracked instance with the stale ConcurrencyStamp, so the retry cannot succeed against SQL Server. Revision (same agent, same level, not counted as an attempt): inject MahyarIdentityDbContext, ReloadAsync the entity before each retry, plus a lost-update test with a second DbContext. T50 F1 (static dummy hash from a default PasswordHasher) accepted.
- D50: launch 7b-L1 reviewed: T46-T49 return_check PASS (keys, validation re-run exit 0), Program.cs diff 5 lines added 0 removed, UC-02 handler and endpoints spot-checked. T49 F1-F4 accepted.
- D51: T51 accepted (return_check PASS once launch-7b-L2.md was rebuilt from the fixed brief; the first FAIL was the orchestrator's stale launch file, Type B). DI and csproj diffs are additions only.
- D52: T50 accepted after D49 revision (return_check PASS, retry reloads via ReloadAsync, write scope PASS for the whole sprint). F1, F2, F3, F5, F6 accepted. No new scheduled tasks created by agents this sprint (checked list).

## Sprint 7c (same session, branch orchestrator/sprint-7b)
- D53: Owner "go" (14:49) on the sprint 7c plan and its gates (automatic removal of abandoned registrations and their User, new account column, in-place edits of IUserRepository.cs, UserRepository.cs, Uc01RegisterUserHandler.cs, Program.cs). Continued in this session (fresh session was recommended).
- D54: adding IUserRepository.Remove and an IAccountGateway member breaks 5 test fakes; with the 3-file limit the sprint has 7 tasks (T52-T58) in the 2 planned launches (Sonnet T52-T54, Haiku T55-T58). Reported to the owner.
- F62 (default): the clean-up stops the batch at the first failure (no throw), reports counts, next run retries; cancellation propagates.
- F63 (default, safety): the clean-up only touches accounts that were never enabled: IsEnabled false AND EnabledAtUtc null AND CreatedAtUtc older than MinimumAge. EnabledAtUtc is set by EnableAccountAsync. A future "disable account" (UC-56) therefore can never be hit by this job.
- F64 (default): first run one Interval after start-up (no run at start, keeps E2E tests quiet); options section "OrphanAccountCleanup" {Enabled true, Interval 01:00:00, MinimumAge 1.00:00:00, BatchSize 100}.
- F65 (default): UC-01 compensation order: remove the User (save with CancellationToken.None, failure swallowed), then delete the account (as before); the original exception is rethrown.
- D55: check_dispatch placeholder hits in 7c (C# generics, '< 1 ->') reviewed as false positives (D42).
- D56: launch 7c-L1 accepted: T52, T53, T54 return_check PASS; S3 compensation, query (F63 filter) and RunOnceAsync (F62) reviewed line by line, no flags.
- D57: launch 7c-L2 accepted: T55-T58 return_check PASS, sprint write scope PASS. T55 flag (zero/negative Interval stops the host) fixed by orchestrator as a minor fix (2 lines: treated as disabled). T56 flags (two existing UC-01 call-list expectations now include Remove + SaveChanges, per F65) accepted. T58 flags accepted.

## 2026-12-13 (repository sync, no orchestrator)
- D58: Owner answered the sprint 7d questions: Q1-Q4 = A (export stored as zipped JSON in a database table and deleted at expiry; built by a background job with GET /api/v1/users/me/exports; pending-deletion state and UserDeletionRequested / UserDeleted events in the Domain; GDPR-style baseline).
- D59: Owner confirmed F42-F46. F43 changed: Tests/Mahyar.Api.Tests added to MahyarApp.sln.
- D60: T37 done: initial migrations generated by a one-off GitHub Actions run (workflow removed afterwards); CI now checks for pending model changes.

## Sprint 7d (2026-12-13)
- F66 (default): login and refresh stay possible during the grace period, so the user can cancel (PersonalData.txt); this differs from ADR-002 point 4, which refuses sign-in.
- F67 (default): every authenticated request checks the account status (one query): deleted user 401, pending deletion 403 except export, deletion and logout endpoints.
- F68 (default): deletion starts 5 minutes after the grace period ends (PersonalData:DeletionSafetyDelay).
- F69 (default): wrong password on the deletion request is 400 identity.invalid_password and counts toward the lockout.
- F70 (default): export "already running" and "limit reached" are 409; failed exports do not count toward the limit.
- F71 (default): no notification when an export is ready (no email channel); the client polls GET /api/v1/users/me/exports.
- F72 (default): Quran import audit records hold no user reference, so UC-56 keeps them unchanged.
- D61: independent review by one agent; findings 1, 2, 3, 7 and the lockout and sign-in part of 6 fixed; 4, 5 and export history left open (low).
- D62: Owner confirmed F66-F72 and the merge of PR #10 (2026-12-13).

## Sprint 8 (2026-12-14) - F73-F80 confirmed by the owner
- F73: bookmarking an already bookmarked verse returns it (200; 201 when new). The default collection is created on first use.
- F74: added beyond the use cases: list endpoints, highlight colour change and removal. No collection rename or delete (no use case).
- F75: lists take limit (default 100, max 200) and an opaque cursor, and return nextCursor; collections are not paged (at most 100).
- F76: per-user limits: 100 collections created, 10000 notes (deleted ones count), 10000 highlights; 409 study.limit_reached.
- F77: a deleted note is kept as a tombstone, is hidden from the API, is included in the export and is removed with the account.
- F78: highlight offsets are UTF-16 positions in the Arabic text, end exclusive; colours Yellow, Green, Blue, Pink.
- F79: verse numbers above 286 are invalid in the Domain (they wrapped around in the smallint column).
- F80: the v1 contract is frozen as committed; required members and nullability follow the C# types.
- D63: independent review by one agent, 8 findings: 2, 3, 4, 5, 6, 8 fixed; 1 fixed except write rate limiting; 7 fixed for overlapping requests only.
- D64: Owner confirmed F73-F80 and the merge of PR #11 (2026-12-14). CI green on master cc5dc0b.
- D65 (2026-12-16): owner installed the API locally; database created from CI-generated SQL scripts; JWT key via user-secrets. See handover items 0b and 0c.

## Sprint 9 (2026-12-16)
- D66: Owner answered OD4: Arabic text from Tanzil (Uthmani Minimal 1.1, CC BY 3.0), one Persian translation only for now: QuranEnc persian_ih v1.1.3-xml.1. The app will be published, so both sources need visible credit. Files and terms are in Content/QuranSources/SOURCES.md. OD5 stays two-person review (D27).
- F81 (default): an administrator is made by listing an existing, enabled account's email in the setting Admin:Emails; the role is granted at start-up. No password in settings; removing an email does not remove the role.
- F82 (default): a translation covers exactly the verses of the imported Quran, one text per verse, texts and footnotes unchanged; max 10000 characters per text. Source URL must be https.
- F83 (default): flow is Import (InReview) -> Approve/Reject (reviewer is not the submitter; rejection needs notes) -> Publish (only if approved). Rejected is final; a correction is imported as a new version. The same language, source and version can be imported once.
- F84 (default): any ContentAdministrator can review; the two-person rule is the only separation of duty (OD5 answered).
- F85 (default): selecting a translation (UC-08) is a read: the client asks for a translation by id. The choice is not stored on the server yet.
- F86 (default): reading endpoints are anonymous like the rest of the Quran; unpublished translations answer 404.
- F87 (default): UC-07 returns every published translation with name, publisher (Translator), source, URL, version and footnotes, so that the app can credit the source.
- F88 (default): UC-21 answers 409 content.quran_not_imported before the Quran text is imported (F27).
- D67: independent review of sprint 9, 7 findings: row version on translations, UC-07 attribution, null-safe input and https URL, request size limit 16 MB, bootstrap per account, documented error responses fixed; the unused SQL ordering and column projection in UC-07 left.
- D68: Owner confirmed F81-F88 and the merge of PR #12 (2026-12-20).

## Sprint 10 (2026-12-21)
- D69: Owner chose: tafsir mechanism first, content later; UC-52 only for translations and tafsirs (Arabic text correction and highlight offsets are later); search engine = SQL Server Full-Text with normalisation in the application (ADR-005, OD6 answered).
- F89 (default): a tafsir may cover only some verses (at least one); text max 100000 characters; same flow as translations (import InReview -> approve by another person -> publish). Reader routes /api/v1/tafsirs (anonymous); admin routes /api/v1/content/tafsirs. Tafsir is not shown in UC-07.
- F90 (default): no tafsir source is chosen yet; the mechanism is tested with test data only. QuranEnc also offers Arabic tafsir (Al-Muyassar); its licence must be read before use.
- F91 (default): UC-52 revisions correct verse texts of a published translation or tafsir. A revision has a reason and 1-500 changed verses, each with old and new text kept for audit. Flow: create (InReview) -> approve by another person (rejection needs notes) -> apply. Only one unfinished revision per translation or tafsir. Readers see the old text until it is applied; applying checks the text is still the one reviewed (409 revision.stale). Admin routes /api/v1/content/revisions.
- F92 (default): footnotes of translations are not changed by a revision.
- ADR-005 written (search engine and normalisation); implementation is sprint 11.
- D70: independent review of sprint 10 (10 findings). Fixed: an approved revision can still be rejected (no dead end); apply checks the content is still published; fewer rows loaded when applying; 32 MB request limit on revisions. Left (low): applier is not stored (only the review needs two people); verse rows have no row version (only revisions change them); revision list has no paging (max 200); an uncovered verse of a partial tafsir answers 400/404 with the generic code; 100000-char text limit to check against real tafsir data.
- D71: Owner confirmed F89-F92 and the merge of PR #13 (2026-12-21). Tafsir content: the owner wants a Shia tafsir (target users are mostly Shia); no openly licensed one was found (Nemooneh, Al-Mizan, Noor are copyrighted; the app-furqan data repo licence covers only its own compilation). The mechanism ships without content; the owner will ask the rights holders for written permission and import later (F90).

## Sprint 11 (2026-12-21)
- F93 (default): UC-32 is GET /api/v1/search?q=&kind=&sourceId=&offset=&limit= (anonymous, 30 requests per minute per IP, setting RateLimiting:Search). It searches the Arabic text and the published translations and tafsirs, words are prefixes and all words must be present, results are in Quran order (surah, verse), max 50 per page, offset up to 1000 (offset paging, not cursor; the list is short). q needs 1-8 words and at least 2 letters.
- F94 (default): UC-53 index = table quran.SearchDocuments (original text + normalised text, rebuildable). Updated after the Quran import, after publishing a translation or tafsir, and after a UC-52 revision is applied; POST /api/v1/content/search/rebuild (administrators) rebuilds everything. If an update fails the content stays saved and the error is only logged; the administrator rebuilds.
- F95 (default): Full-Text index is made by the migration only when SQL Server has Full-Text installed; otherwise the search uses LIKE with the same prefix meaning. Full-Text fills its index a few seconds after a change. No stop words.
- F96 (default): UC-34 Search by Topic is not built: the project has no topic data. It needs a topic source (like tafsir) and a licence; moved after the owner decides.
- D72: independent review of sprint 11, 8 findings. Fixed: failed index write no longer leaves rows in the change tracker; Full-Text detection needs no special permission; LIKE and Full-Text have the same meaning; stoplist off and noise-word errors give an empty result; words split on punctuation, NFKC; rate limit; offset max 1000; cancellation is not swallowed. Left: index writes share the request's database connection (own context later); a delete+insert replace locks the table while a large source is replaced; no automatic repair when an update fails.
- D73: Owner confirmed F93-F96 and the merge of PR #14 (2026-12-24).

## Sprint 12 (2026-12-27)
- D74: Owner chose for OD8: the recitation mechanism is built without audio for now (like tafsir). No audio file is stored. Found: Islamic Network (alquran.cloud) CDN is free and key-less with verse-by-verse recitations (for example Alafasy) but the recitations stay the copyright of their reciters (personal and educational use allowed; for a commercial product reciters may ask to remove them); Parhizgar recitations exist only in paid apps. An administrator registers a reciter, an https address template and the licence note when a source is allowed.
- F97 (default): UC-42 reminders: a time of day in an IANA time zone (for example Asia/Tehran), chosen days (empty = every day), optional reading plan of the user and a text up to 200 characters; at most 10 per user; can be disabled/enabled and deleted. Routes /api/v1/reminders (authenticated). A time that does not exist (clock change) fires when the gap ends; an ambiguous time fires once.
- F98 (default): UC-43 delivery is in-app only: a background service (every 30 seconds, setting Reminders:DeliveryIntervalSeconds, 0 = off) writes a notification for each due reminder and moves the reminder to its next time (a late reminder is delivered once). Notifications: GET /api/v1/notifications (unreadOnly, paging), unread-count, POST /{id}/read; kept 60 days. Push messages are later (needs a provider and device tokens). Reminders and notifications are in the data export and deleted with the account.
- F99 (default): UC-09: GET /api/v1/recitations (active reciters), GET /api/v1/recitations/{id}/surahs/{s}/verses/{v} returns the audio address, reciter, source and licence note; admin routes /api/v1/content/recitations (register, list all, activate, deactivate). The template must be https with a public host name (no IP, localhost, user name or other port) and the placeholders only after the host.
- F100 (default): UC-10 GET /api/v1/verses/{s}/{v}/copy and UC-11 /share (optional translationId of a published translation): the Arabic text is the stored text unchanged; the share text adds the reference, the surah name and the credit of the translation. A web link is not given yet (there is no public web address).
- D75: independent review of sprint 12, 10 findings. Fixed: one bad reminder cannot block the others (it is disabled), conflicts restart the batch, cleanup runs on its own, unknown time zone falls back to UTC, IANA names only, gaps in the clock handled by steps, enabling or editing the text does not skip a due time, recitation addresses hardened. Left: users in the deletion grace period can still get notifications (removed with the account); the 10-reminder limit is a soft limit under parallel requests; notification paging uses an offset; recitation reads have no rate limit.
- D76: Owner confirmed F97-F100, D74 and the merge of PR #15 (2026-12-29).


## Sprint 13 (release readiness)
- F101: Operations hardening in Api/Operations: `/health/live` (process only) and `/health/ready` (both databases; answers only Healthy/Unhealthy), security headers on every response (CSP only outside Development), CORS closed unless `Cors:AllowedOrigins` lists plain origins (OD10), forwarded headers only from `ForwardedHeaders:KnownProxies`, optional JSON logs (`Logging:Json`), Meter "Mahyar" with reminders-delivered and unhandled-error counters.
- F102: Problem titles are Persian when Accept-Language prefers fa, English otherwise (F22); `Content-Language` is set; the missing 429 title (it was "Internal Server Error") and a 413 title were added. Stable `code` stays the contract for clients.
- F103: OD9 decided: Windows server with IIS and own SQL Server. Delivery: workflow `publish-package` (zip artifact), guide `Documentations/06-Release/IIS-Deployment-fa.md`, backup script `tools/ops/backup-mahyar.sql`, k6 script `tools/loadtest/quran-read.js` (not run in the cloud; must be run by the owner on staging), traceability `Documentations/06-Release/Traceability.md`.
- F104: Security review fixes: refresh during a temporary lockout no longer revokes the session family; identity endpoints limited to 8 KB bodies; 413 reported as 413; startup warning when KnownProxies is empty outside Development.
- D77 (accepted risk): registration has no e-mail confirmation, so an address listed in `Admin:Emails` before its owner registers it could be claimed by someone else. Procedure: register the admin account first, then list it; remove the entry afterwards. Revisit when e-mail confirmation is built.
- D78 (accepted, low): `/health/ready` is anonymous and opens two connections per call; throttle at the proxy if needed. No maximum password length is enforced (hashing cost is independent of length).
