TASK: T54
STATUS: DONE
SUMMARY: Added OrphanAccountCleanupOptions, OrphanAccountCleanupResult and OrphanAccountCleanup in Applications/Mahyar.Application/Identity/Cleanup. RunOnceAsync removes the User (saved) before the account, stops at the first non-cancellation failure and rethrows cancellation.
VALIDATION: the grep chain from the T54 brief, run from /home/claude/mahyarapp, exit code 0
  exit=0 (last output line: exit=0)
CHECKS:
pass - declarations exactly as INTERFACES
pass - User removed and saved before account deleted
pass - first failure sets StoppedOnError and breaks without throwing; OperationCanceledException rethrown
FLAGS: none
QUESTIONS: none
SUSPECT: none
FILES: Applications/Mahyar.Application/Identity/Cleanup/OrphanAccountCleanupOptions.cs, OrphanAccountCleanupResult.cs, OrphanAccountCleanup.cs, handover/orchestrator/outputs/T54/return.md
NOTE: depends on T52 and T53 interfaces; not compiled (no SDK). Files use implicit usings (enabled in the project).
