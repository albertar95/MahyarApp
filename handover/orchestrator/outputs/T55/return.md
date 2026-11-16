TASK: T55
STATUS: DONE
SUMMARY: Added OrphanAccountCleanupHostedService (PeriodicTimer, one interval after start, per-run scope, errors logged and the loop continues) and registered it with the options singleton, the scoped OrphanAccountCleanup and AddHostedService in Program.cs. Added the OrphanAccountCleanup section (Enabled true, Interval 01:00:00, MinimumAge 1.00:00:00, BatchSize 100) to appsettings.json after Jwt.
VALIDATION: grep -q "class OrphanAccountCleanupHostedService : BackgroundService" ... && grep -q "PeriodicTimer" ... && grep -q "AddHostedService<OrphanAccountCleanupHostedService>()" Api/Mahyar.Api/Program.cs && grep -q "AddScoped<OrphanAccountCleanup>()" Api/Mahyar.Api/Program.cs && python3 -c "...assert d==...['OrphanAccountCleanup']..." && test -z "$(git diff --numstat -- Api/Mahyar.Api/Program.cs | awk '$2>0')" ; echo "exit=$?"
  output: (no output from the commands)
  exit=0
CHECKS:
- hosted service as described; no run before the first tick - pass (ExecuteAsync returns when Enabled is false; otherwise the loop awaits timer.WaitForNextTickAsync before the first RunOnceAsync)
- Program.cs: only the using lines and the four registration lines added - pass (git diff --numstat: 6 added, 0 deleted; 2 using lines, plus the options var line, AddSingleton, AddScoped, AddHostedService)
- appsettings.json valid JSON with the new section - pass (parsed with utf-8-sig; values match)
FLAGS:
F1 | Decision: Program.cs also needed the first registration line that the brief lists as "var orphanCleanupOptions = ..." | Chose: added it exactly as the brief's step 2 text gives it, so the Program.cs diff is 6 added lines | Other options: none | If wrong: remove the var line and pass the options inline
F2 | Decision: Hosted service placement of the using lines in Program.cs | Chose: inserted "using Mahyar.Api.Background;" before "using Mahyar.Api.Endpoints;" and "using Mahyar.Application.Identity.Cleanup;" before "using Mahyar.Application.Identity.Tokens;" to keep sorted order | Other options: append at the end of the using block | If wrong: only ordering changes
F3 | Decision: registration placed after the Logout handler registration | Chose: inside the identity registration block | Other options: after the Uc03 handler | If wrong: ordering only
F4 | Note: PeriodicTimer throws ArgumentOutOfRangeException for a zero or negative Interval; that throw happens before the loop and is not caught, so a bad Interval value stops the host under the default BackgroundService behaviour | Chose: left as written in the brief (no extra validation) | Other options: validate Interval in the hosted service or in OrphanAccountCleanupOptions | If wrong: add a guard in ExecuteAsync
F5 | Note: the brief's registration validation greps "AddScoped<OrphanAccountCleanup>()" and "AddHostedService<OrphanAccountCleanupHostedService>()" match the code lines "...>();" as a substring, so they pass; the code itself is unchanged from the brief
QUESTIONS: none
SUSPECT: none
FILES:
- Api/Mahyar.Api/Background/OrphanAccountCleanupHostedService.cs (created, 59 lines)
- Api/Mahyar.Api/Program.cs (modified, +6 lines)
- Api/Mahyar.Api/appsettings.json (modified, +6 lines)
- handover/orchestrator/outputs/T55/return.md (created)
CLEANUP: no build or temporary files created; none to remove. Not run: dotnet build and tests (no .NET SDK here; CI runs them).
