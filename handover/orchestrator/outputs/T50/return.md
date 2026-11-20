TASK: T50
STATUS: DONE
SUMMARY: AuthenticationGateway now retries the lockout counter (max 3 attempts, re-reading the account) and verifies a dummy hash on the missing, disabled and locked-out paths; all return values are unchanged. Per D49 the retry now reloads the row through MahyarIdentityDbContext (third ctor parameter) instead of FindByIdAsync. Added 8 gateway tests and 6 Facts plus 1 Theory (incl. a DI registration test per D48) for CommonPasswordValidator; not compiled or run (no SDK), CI will.
VALIDATION: (T50 command, re-run after D49, from /home/claude/mahyarapp) exit=0
CHECKS:
 - AccessFailedAsync result checked with at most 3 attempts: pass - RecordAccessFailureAsync loop; on all failures it returns the normal failure result, never throws.
 - dummy hash verification on missing, disabled and locked-out paths: pass - BurnHashTime before each early return.
 - at least 5 tests in each file: pass - 8 Facts in AuthenticationGatewayTests, 6 Facts + 1 Theory in CommonPasswordValidatorTests ("1234567890" confirmed by grep at line 1159 of the list).
FLAGS:
 F1 | Decision: dummy hash is static and must be computed with "the same hasher" | Chose: static Lazy hash made with a new PasswordHasher<MahyarAccount> (default hasher, same type Identity registers); the injected hasher only verifies | Other options: compute lazily with the injected hasher (not static) | If wrong: swap the Lazy for an instance field.
 F5 | Decision (D49): reload via _dbContext.Entry(current).ReloadAsync(token); stop when the entry is Detached; no FindByIdAsync | Chose: as D49 | Other options: none | If wrong: retry would reuse a stale stamp.
 F6 | Decision: real lost-update test asserts the stale UpdateAsync fails first (proves EF InMemory raises the concurrency failure) and then AccessFailedCount == 3 (second context value 2 + 1) | Chose: that; if InMemory does not raise it the first assert fails visibly instead of faking | If wrong: test only; not run (no SDK), CI decides.
 F2 | Decision: after a failed attempt the fresh account instance is used for the IsLockedOutAsync check | Chose: yes, so the lockout state is current | Other options: reuse the old instance | If wrong: result could miss a lockout set by a parallel request.
 F3 | Decision: tests use AddUserManager<FlakyUserManager> in DI, hasher decorator passed to the gateway directly | Chose: that | Other options: construct UserManager by hand | If wrong: tests only.
QUESTIONS: none
SUSPECT: none
FILES: Infrastructure/Mahyar.Infrastructure/Identity/AuthenticationGateway.cs (modified, BOM kept); Tests/Mahyar.Infrastructure.Tests/Identity/AuthenticationGatewayTests.cs (new); Tests/Mahyar.Infrastructure.Tests/Identity/CommonPasswordValidatorTests.cs (new); handover/orchestrator/outputs/T50/return.md. No temporary files created.
