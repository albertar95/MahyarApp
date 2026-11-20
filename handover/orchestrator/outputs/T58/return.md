TASK: T58
STATUS: DONE
SUMMARY: Wrote the Application tests for OrphanAccountCleanup (cutoff and batch size, empty batch, removal before account deletion, account-only path, stop-on-first-failure, cancellation), the Infrastructure tests for AccountGateway's enabled timestamp, creation timestamp and abandoned-registration query, and the Persistence test for removing a user and its profile. Checked against the interfaces, the cleanup and gateway code already written by the other agents (read only).
VALIDATION: test $(grep -c "\[Fact\]" Tests/Mahyar.Application.Tests/Identity/OrphanAccountCleanupTests.cs) -ge 5 && test $(grep -c "\[Fact\]" Tests/Mahyar.Infrastructure.Tests/Identity/AccountGatewayCleanupTests.cs) -ge 4 && test $(grep -c "\[Fact\]" Tests/Mahyar.Persistence.Tests/Identity/UserRemoveTests.cs) -ge 1 ; echo "exit=$?"
  output: (no output from the commands; counts 6, 7, 1)
  exit=0
CHECKS:
- at least 5 [Fact] in the Application file, 4 in the Infrastructure file, 1 in the Persistence file - pass (6, 7, 1)
- one behaviour per test; names Method_State_Expected - pass (names follow RunOnceAsync_State_Expected or Method_Expected)
FLAGS:
F1 | Decision: how the cancellation test makes the gateway report cancellation | Chose: a small private IAccountGateway whose ListAbandonedRegistrationsAsync returns a faulted task with OperationCanceledException (the shared fake does not observe tokens) | Other options: add a token-observing mode to FakeAccountGateway (not allowed: fakes are T56's files) | If wrong: swap for a fake change in T56
F2 | Decision: Infrastructure test setup | Chose: AddIdentityCore plus EF InMemory with no AddUserManager/AddRoles and no common-password validator (the brief allows it only if DependencyInjection.cs is copied, which it is not) | Other options: copy DependencyInjection.cs setup | If wrong: none expected; the password "Correct-Horse-Battery-77" is not common
F3 | Decision: AccountGateway namespace | Chose: Mahyar.Infrastructure.Identity (same folder and namespace as AuthenticationGateway; the brief does not name it) | Other options: none | If wrong: fix the using line
F4 | Decision: "no UserProfile row remains" check | Chose: checkContext.Set<UserProfile>() empty; UserProfile is mapped as an entity (UserProfileConfiguration), so Set<> is valid | Other options: check through the repository only | If wrong: none expected
F5 | Decision: UsersRemoved in the DeleteFails test | Chose: expected 1 for the first id, because the implementation counts a user once its SaveChanges succeeds (confirmed in OrphanAccountCleanup.cs, read only) | Other options: 0 | If wrong: change the expected value
F6 | Decision: Remove test loads the user through GetByIdAsync before Remove | Chose: so the profile is tracked and removed in both SQL and InMemory; the brief says "Remove + save in a new context" | Other options: Remove a new User instance attached by Id | If wrong: none expected
F7 | Note: AccountCreationResult.Succeeded is not asserted in the Infrastructure file; creation is checked by reading the stored account instead
QUESTIONS: none
SUSPECT: none
FILES:
- Tests/Mahyar.Application.Tests/Identity/OrphanAccountCleanupTests.cs (created)
- Tests/Mahyar.Infrastructure.Tests/Identity/AccountGatewayCleanupTests.cs (created)
- Tests/Mahyar.Persistence.Tests/Identity/UserRemoveTests.cs (created)
- handover/orchestrator/outputs/T58/return.md (created)
CLEANUP: no temporary files created. Not run: dotnet build and tests (no .NET SDK; CI runs them). Depends on T56 fakes (FakeAccountGateway.ThrowOnDeleteFor etc.) and on the code by other agents matching the interfaces.
