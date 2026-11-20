TASK: T56
STATUS: DONE
SUMMARY: FakeUserRepository gained Stored, Removed, ThrowOnRemove and Remove, and GetByIdAsync now returns the stored user; FakeAccountGateway gained the abandoned-registration query and the delete recording and failure set. Seven new UC-01 compensation tests were added and two existing expected call lists were updated for the new Remove and SaveChanges calls.
VALIDATION: grep -q "public void Remove(User user)" Tests/Mahyar.Application.Tests/Fakes/FakeUserRepository.cs && grep -q "ListAbandonedRegistrationsAsync(DateTime createdBeforeUtc, int maxCount, CancellationToken cancellationToken)" Tests/Mahyar.Application.Tests/Fakes/FakeAccountGateway.cs && grep -q "ThrowOnDeleteFor" Tests/Mahyar.Application.Tests/Fakes/FakeAccountGateway.cs && test $(git diff -U0 -- Tests/Mahyar.Application.Tests/Identity/Uc01RegisterUserHandlerTests.cs | grep -c "^+.*\[Fact\]") -ge 3 ; echo "exit=$?"
  output: (no output from the commands; 7 [Fact] lines added)
  exit=0
CHECKS:
- fakes implement the new members exactly as described - pass (all listed members added; GetByIdAsync comment adjusted; ListAbandoned signature is on one line so the brief grep matches)
- at least 3 new compensation tests - pass (7 new [Fact] tests, listed below)
FLAGS:
F1 | Decision: existing test Register_save_failure_deletes_the_disabled_account_and_rethrows_the_same_exception expected call list | Chose: changed to ExistsByEmail, CreateDisabledAccount, Add, SaveChanges, Remove, SaveChanges, DeleteAccount (F65 compensation runs Remove then SaveChanges before DeleteAccount) | Other options: keep the old list and add a separate test | If wrong: revert that one expected list
F2 | Decision: existing test Register_enable_failure_deletes_the_disabled_account_and_rethrows_the_same_exception expected call list | Chose: appended Remove, SaveChanges before DeleteAccount (same reason as F1) | Other options: as F1 | If wrong: revert that one expected list
F3 | Decision: whether ThrowOnRemove records the call | Chose: Remove records "Remove" first, then throws before adding to Removed | Other options: throw without recording | If wrong: only the Removed list of a failed remove changes; no test depends on it
F4 | Decision: DeleteAccountAsync failure style | Chose: kept the existing faulted-task style (Task.FromException) for ThrowOnDelete and ThrowOnDeleteFor, as the existing fake did | Other options: throw synchronously | If wrong: only an await-vs-throw change
F5 | Decision: ThrowOnDeleteFor is checked alongside ThrowOnDelete and the id is recorded in DeletedUserIds only on success | Chose: as brief | Other options: none | If wrong: none expected
F6 | Note: the GetByIdAsync throw line and the DeleteAccountAsync return line were replaced (1 deleted line each in the two gateway/repository fakes); the two Uc01 expected lists are the only other edited existing lines
F7 | Note: the new tests use HandleAsync_..._... names from the brief example (Method_State_Expected) while the existing tests in the file use Register_...; left the existing names unchanged
NEW TESTS: HandleAsync_EnableFails_RemovesUserThenDeletesAccount; HandleAsync_EnableFails_RemovesTheAddedUser; HandleAsync_EnableFails_RethrowsTheEnableException; HandleAsync_SaveFails_RemovesTheUnsavedUser; HandleAsync_SaveFails_RethrowsTheSaveException; HandleAsync_RemoveFails_StillDeletesTheAccount; HandleAsync_RemoveFails_RethrowsTheEnableException
QUESTIONS: none
SUSPECT: none
FILES:
- Tests/Mahyar.Application.Tests/Fakes/FakeUserRepository.cs (modified)
- Tests/Mahyar.Application.Tests/Fakes/FakeAccountGateway.cs (modified)
- Tests/Mahyar.Application.Tests/Identity/Uc01RegisterUserHandlerTests.cs (modified)
- handover/orchestrator/outputs/T56/return.md (created)
CLEANUP: no temporary files created. Not run: dotnet build and tests (no .NET SDK; CI runs them). Note: the new UC-01 tests depend on T53 implementing compensation exactly as F65 describes.
