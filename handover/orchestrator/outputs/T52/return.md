TASK: T52
STATUS: DONE
SUMMARY: MahyarAccount gets CreatedAtUtc and EnabledAtUtc; AccountGateway takes TimeProvider, stamps both times and implements ListAbandonedRegistrationsAsync (F63). IAccountGateway has the new member after DeleteAccountAsync.
VALIDATION: the grep chain from the T52 brief, run from /home/claude/mahyarapp, exit code 0
  exit=0 (last output line: exit=0)
CHECKS:
pass - signatures exactly as INTERFACES
pass - CreatedAtUtc set on create, EnabledAtUtc set once on first enable
pass - query filters !IsEnabled, EnabledAtUtc == null, CreatedAtUtc < cut-off; OrderBy, Take, maxCount < 1 returns empty list
FLAGS: none
QUESTIONS: none
SUSPECT: none
FILES: Infrastructure/Mahyar.Infrastructure/Identity/MahyarAccount.cs, Infrastructure/Mahyar.Infrastructure/Identity/AccountGateway.cs, Applications/Mahyar.Application/Identity/IAccountGateway.cs, handover/orchestrator/outputs/T52/return.md
NOTE: 5 test fakes implement IAccountGateway/IUserRepository; they are updated by other tasks and were not touched. Not compiled (no SDK).
