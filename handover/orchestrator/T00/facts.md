# T00 facts

Base for all paths: /mnt/user-data/uploads/MahyarApp/ (read-only). Quotes are trimmed code/text lines; line numbers from `cat -n`.

## ReadingPlan
Source: Domains/Mahyar.Domain/Reading/ReadingPlan.cs

- Status enum (lines 8-14): `Active = 1`, `Completed = 2`, `Paused = 3`, `Cancelled = 4`
- Public members:
  - `public UserId UserId { get; private set; }` (:25), `public ReadingGoal Goal { get; private set; }` (:26), `public ReadingProgress Progress { get; private set; }` (:27), `public DateOnly StartDate { get; private set; }` (:28), `public ReadingPlanStatus Status { get; private set; }` (:29)
  - `public static ReadingPlan Create(ReadingPlanId id, UserId userId, ReadingGoal goal, DateOnly startDate)` (:45-49)
  - `public void UpdateGoal(ReadingGoal newGoal)` (:60)
  - `public void Pause()` (:69)
  - `public void Resume()` (:75)
  - `public void ApplyProgress(ReadingProgress progress)` (:87)
  - No public constructor (private ctor at :31).
- Events raised:
  - `Create` -> `RaiseDomainEvent(new ReadingPlanCreated(id, userId));` (:53)
  - `UpdateGoal` -> `RaiseDomainEvent(new ReadingPlanUpdated(Id));` (:66)
  - `ApplyProgress` -> `RaiseDomainEvent(new ReadingProgressUpdated(Id, progress));` (:93)
  - `ApplyProgress` (only when complete) -> `RaiseDomainEvent(new ReadingGoalCompleted(Id, UserId));` (:98)
  - `Pause` and `Resume` raise no event.
- Guards:
  - Pause(): line 71 `EnsureNotCompleted();` then line 72 `Status = ReadingPlanStatus.Paused;`
  - Resume(): line 77 `EnsureNotCompleted();` then line 78 `Status = ReadingPlanStatus.Active;`
  - `EnsureNotCompleted()` (:102-106): `if (Status == ReadingPlanStatus.Completed)` throws `InvalidOperationException("A completed reading plan cannot be modified.")`
  - Pause/Resume do not check the current status (Resume on an Active plan is allowed).
  - UpdateGoal (:62) and ApplyProgress (:89) also call EnsureNotCompleted().
- Cancel: no method exists. `Cancelled = 4` (:13) is declared but nothing assigns it (case-insensitive grep of Reading/ finds only :13).

## ReadingSession
Source: Domains/Mahyar.Domain/Reading/ReadingSession.cs

- Status enum (lines 8-13): `Started = 1`, `Paused = 2`, `Completed = 3`
- Public members:
  - `public ReadingPlanId? ReadingPlanId { get; private set; }` (:23), `public ReadingSessionStatus Status` (:24), `public DateTime StartedAtUtc` (:25), `public DateTime? CompletedAtUtc` (:26), `public VerseReference? LastPosition` (:27)
  - `public static ReadingSession Start(ReadingSessionId id, UserId userId, ReadingPlanId? readingPlanId, DateTime startedAtUtc)` (:42-46)
  - `public void Pause()` (:55)
  - `public void Resume()` (:64)
  - `public void Complete(VerseReference lastPosition, DateTime completedAtUtc)` (:78)
  - `public ReadingDuration? Duration` (:90-93)
- Events raised:
  - `Start` -> `session.RaiseDomainEvent(new ReadingSessionStarted(id, userId));` (:50)
  - `Pause` -> `RaiseDomainEvent(new ReadingSessionPaused(Id));` (:61)
  - `Resume` -> `RaiseDomainEvent(new ReadingSessionResumed(Id));` (:71)
  - `Complete` -> `RaiseDomainEvent(new ReadingSessionCompleted(Id, UserId, ReadingPlanId, lastPosition));` (:87)
- Guards:
  - Pause(): line 57 `EnsureActive();`; EnsureActive (:95-99) throws `"Only an active session can be paused."` unless `Status == Started`
  - Resume(): line 66 `if (Status != ReadingSessionStatus.Paused)` throws `"Only a paused session can be resumed."`
  - Complete(): line 80 `if (Status == ReadingSessionStatus.Completed)` throws `"This reading session has already been completed."`. A Paused session can be completed (guard checks only Completed).
- No Cancel method.
- Note: ReadingSession does NOT raise ReadingProgressUpdated. Its comment in ReadingEvents.cs:29 says it is raised alongside ReadingSessionCompleted, but the only raise site is ReadingPlan.cs:93.

## ReadingGoal
Source: Domains/Mahyar.Domain/Reading/ReadingGoalAndProgress.cs

Types in this file:
- `public enum ReadingFrequency` (:8-13): `Daily = 1`, `Weekly = 2`, `Custom = 3`
- `public sealed class ReadingGoal : ValueObject` (:16-40)
  - private ctor `ReadingGoal(ReadingRange target, ReadingFrequency frequency, DateOnly? deadline)` (:22)
  - factory `public static ReadingGoal Create(ReadingRange target, ReadingFrequency frequency, DateOnly? deadline)` (:29-32): `return new ReadingGoal(target, frequency, deadline);`
  - Validation: none. Create does not check target, frequency or deadline.
- `public sealed class ReadingProgress : ValueObject` (:43-72)
  - `public static ReadingProgress NotStarted() => new(null, 0);` (:54), no validation
  - `public static ReadingProgress Create(VerseReference currentPosition, double percentageComplete)` (:56)
  - Validation (:58-60): `if (percentageComplete is < 0 or > 100)` throws `ArgumentOutOfRangeException(... "Progress must be between 0 and 100.")`. No null check on currentPosition.
  - `public bool IsComplete => PercentageComplete >= 100;` (:65)
- `public sealed class ReadingDuration : ValueObject` (:75-96)
  - `public static ReadingDuration Create(TimeSpan value)` (:84)
  - Validation (:86-87): `if (value < TimeSpan.Zero)` throws `ArgumentOutOfRangeException(... "Duration cannot be negative.")`
- Dependency not in the brief inputs: `ReadingRange` (type of ReadingGoal.Target, :18) is defined in Domains/Mahyar.Domain/Reading/ReadingRange.cs (42 lines). Not read; its validation is unknown.

## Events
Source: Domains/Mahyar.Domain/Reading/Events/ReadingEvents.cs (namespace Mahyar.Domain.Reading.Events). All are `sealed record ... : DomainEvent`. 8 events.

- :7 `ReadingPlanCreated(ReadingPlanId ReadingPlanId, UserId UserId)`
- :10 `ReadingPlanUpdated(ReadingPlanId ReadingPlanId)`
- :13 `ReadingGoalCompleted(ReadingPlanId ReadingPlanId, UserId UserId)`
- :16 `ReadingSessionStarted(ReadingSessionId ReadingSessionId, UserId UserId)`
- :18 `ReadingSessionPaused(ReadingSessionId ReadingSessionId)`
- :20 `ReadingSessionResumed(ReadingSessionId ReadingSessionId)`
- :23-27 `ReadingSessionCompleted(ReadingSessionId ReadingSessionId, UserId UserId, ReadingPlanId? ReadingPlanId, VerseReference LastPosition)`
- :30-32 `ReadingProgressUpdated(ReadingPlanId ReadingPlanId, ReadingProgress Progress)`

## Surah
Source: Domains/Mahyar.Domain/QuranContent/Surah.cs. Only one line mentions UC-48 or UC-52.

- Surah.cs:18 `or corrected through the administrative content-import pipeline (UC-48, UC-52),`
- No UC-52 mention elsewhere in this file.

## Use cases that mention reading schedule or ReadingScheduleService
Source: Documentations/04-Phase3/1.usecases/Usecase.txt. Only UC-21 and UC-22 mention a reading schedule.

- UC-21 Create Reading Plan (section 4, Reading Plans): line 916 `- Generated schedule must not contain invalid Quranic ranges.` Also line 936 `- ReadingScheduleService` (Input).
- UC-22 Update Reading Plan (section 4): line 962 `3. Recalculate schedule.` Also line 981 `- ReadingScheduleService` (Input).
- Excluded (not reading schedules): UC-29 line 1264 "4. Generate revision schedule." (memorization); UC-31 line 1339 "UC-31 — Schedule Revision" (memorization); UC-42 line 1846 "1. User specifies reminder schedule." (reminders).
- ReadingScheduleService is not defined in the input code. It appears only in comments at ReadingPlan.cs:19 and :59.

## Use cases about data export, deletion or retention
- Export: none.
- Retention: none.
- Deletion (only user-content deletion, not account deletion):
  - UC-13 Remove Bookmark: Usecase.txt:552 `Goal: Remove a saved verse.`
  - UC-18 Delete Note: Usecase.txt:770 `Goal: Delete a personal note.`
- No account deletion use case found.

## Solution
Source: MahyarApp.sln (63 lines). Project entries (name, path):
- Src (solution folder) `{02EA681E-C7D8-13C7-8484-4AC65E1B71E8}`
- Documentation (solution folder) `{36ED56ED-2CE6-4726-9F5C-66BCE177F500}`
- Test (solution folder) `{9978C971-630B-4FA3-B52C-ECD628A07B35}`
- Mahyar.Documentation: `Documentations\Mahyar.Documentation.csproj`
- Domain (solution folder) `{7BA398CB-20AD-4E71-B167-CA95F21BD72D}`
- Application (solution folder) `{DE49BA26-CA55-4551-A2BF-21FBEC9CA52C}`
- Infrastructure (solution folder) `{800DB843-FA44-41A1-8D33-21296B78ED42}`
- Persistence (solution folder) `{6C8AD914-13B8-48EB-8407-5504CD0D1868}`
- Api (solution folder) `{F35D7662-1215-43C7-B995-54E1742F85A9}`
- Mahyar.Domain: `Domains\Mahyar.Domain\Mahyar.Domain.csproj`
- Mahyar.Application: `Applications\Mahyar.Application\Mahyar.Application.csproj`

Nesting (sln:50-58): Mahyar.Documentation under Documentation; Domain, Application, Infrastructure, Persistence, Api under Src; Mahyar.Domain under Domain; Mahyar.Application under Application.
Only Mahyar.Documentation, Mahyar.Domain and Mahyar.Application have project build configs (sln:34-45).

## gitignore
Source: .gitignore (362 lines)
- `.vs/` present: line 37 `.vs/` (under line 36 `# Visual Studio 2015/2017 cache/options directory`)
- `bin/` present: line 30 `[Bb]in/`
- `obj/` present: line 31 `[Oo]bj/`
