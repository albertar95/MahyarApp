TASK: T49
STATUS: DONE
SUMMARY: PUT /api/v1/users/me/profile and PUT /api/v1/users/me/preferences are mapped in the new Api/Mahyar.Api/Endpoints/UserEndpoints.cs, with the user id taken from the token and a 200 result from the handler. Program.cs gets the two handler registrations, two using lines and one MapUserEndpoints call, with no lines removed (git numstat: 5 added, 0 deleted). Four SQL Server end-to-end tests are in Tests/Mahyar.Api.Tests/E2E/UserEndToEndTests.cs (profile 200, dark theme 200 with "Dark", unknown theme 400 with identity.invalid_theme, profile without token 401).
VALIDATION: cd /home/claude/mahyarapp && grep checks for the route strings, the two handler registrations and MapUserEndpoints, the SqlServerFact count (>= 4), and "git diff --numstat -- Api/Mahyar.Api/Program.cs" showing no deleted lines; echo "exit=$?" -> exit=0
CHECKS:
- UserEndpoints.cs maps both PUT routes under /api/v1/users - pass (Prefix "/api/v1/users", MapPut "/me/profile" and "/me/preferences")
- Program.cs: exactly two handler registrations, the using lines and one MapUserEndpoints call added; nothing removed - pass (numstat 5 additions, 0 deletions)
- UserEndToEndTests.cs has at least 4 [SqlServerFact] tests - pass (4 tests, grep count 4)
- not run: no .NET SDK and no SQL Server here; CI builds and runs the E2E tests
FLAGS:
- F1 | Decision: order of the new lines in Program.cs | Chose: using lines after Uc01RegisterUser (alphabetical), the two registrations directly after the LogoutHandler registration, MapUserEndpoints directly after MapReadingEndpoints | Other options: after the Uc01 registration line | If wrong: only the position changes; behaviour is the same
- F2 | Decision: null DisplayName, Language or Theme | Chose: pass string.Empty as the brief says | Other options: none needed | If wrong: none. Observed: DisplayName.Create and Language.Create throw ArgumentException, which ProblemDetailsExceptionHandler maps to 400 validation.invalid_argument; an invalid theme maps to 400 identity.invalid_theme as the test expects
- F3 | Decision: E2E test setup | Chose: _fixture.RegisterAndLoginAsync() (already in E2EFixture) for each user | Other options: inline register and login as TokenEndToEndTests does | If wrong: none, same calls
- F4 | Note: ApiEndToEndTests.cs was listed in INPUTS but was not read; TokenEndToEndTests.cs and E2EFixture.cs were used as the pattern (same fixture and attribute)
SUSPECT: none
QUESTIONS: none
FILES:
- Api/Mahyar.Api/Endpoints/UserEndpoints.cs (new)
- Tests/Mahyar.Api.Tests/E2E/UserEndToEndTests.cs (new)
- Api/Mahyar.Api/Program.cs (modified: 5 lines added)
- handover/orchestrator/outputs/T49/return.md (new)
NOTE: git status also shows other modified or untracked files (Infrastructure/*, handover/orchestrator/decisions.md, task-board.md, tasks-L2.txt) that this task did not touch.
