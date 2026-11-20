# Handover - MahyarApp (orchestrator)
Prompt version: Orchestrator v6.8 - Last updated: 2026-11-16 15:20 Tehran - Mode: Auto (sub-agents, cloud clone) - Path: Full
Repo: https://github.com/albertar95/MahyarApp. Branches orchestrator/sprint-6 -> sprint-7 -> sprint-7b (holds 7b and 7c) are stacked, all CI green, none merged yet. CI builds every csproj and runs every Tests/*.csproj on .NET 8, now with a SQL Server service for the API E2E tests. No .NET SDK in the cloud session: CI is the validation; read results and job logs through the GitHub API (job logs are readable without a token).

## In one minute
Last time: sprints 7b and 7c done on branch orchestrator/sprint-7b. 7b: UC-02/UC-03 + PUT /api/v1/users/me/profile|preferences, common-password check, S1/S2 login fixes. 7c: S3 (UC-01 compensation removes the User), MahyarAccount.CreatedAtUtc/EnabledAtUtc, OrphanAccountCleanup + hourly hosted service (only never-enabled accounts older than 24 h, F63). CI green on 09fb4c0: 293 tests (Api 18, Application 117, Domain 85, Infrastructure 44, Persistence 29).
Now:       stopped at the sprint 7c checkpoint; 7d questions sent to the owner.
Next:      new session -> answer/confirm the 7d questions (see Waiting on the user) -> plan and run sprint 7d (UC-55 Export My Data, UC-56 Delete My Account; numbers from D46).

## Goal
Build the MahyarApp MVP backend (Quran companion, .NET 8, DDD): the 36 use cases in Documentations/04-Phase3/2.mvp/MvpScope.txt. Sprint list for the owner: handover/sprints.md.

## Where we are
Stop: sprint 7c checkpoint. Done: sprints 1-6, 7a, 7b, 7c. Remaining: 7d, sprints 8-13 (roadmap.md v2.0; sprint 7 split per D47).
Security review: handover/orchestrator/reviews/T39-security-review.md (S2-S5 Verified, S1 Unverified, rest Low/planned).

## Decisions that shape the remaining work
decisions.md D13-D57, F13-F65. Key: one branch + PR per sprint; owner makes EF migrations locally (D32); reading times read back as UTC (F42); E2E tests skip without ConnectionStrings__Mahyar; architecture tests enforce ADR-004 reference table; JWT key only from user-secrets; EF ctors marked "// EF Core materialisation only." approved (OD1).

## Waiting on the user
0. Sprint 7d questions (UC-55/56): Q1 export storage: A) database table holding the zipped JSON, deleted at expiry (rec.) B) file folder on the server. Q2 export build: A) background job like the clean-up, status via GET /api/v1/users/me/exports (rec., no email channel exists) B) built synchronously in the request. Q3 Domain change: A) add a pending-deletion state (DeletionRequestedAtUtc, ScheduledDeletionAtUtc) and events UserDeletionRequested / UserDeleted to the User aggregate (rec.) B) keep it outside the Domain. Q4 legal regime (PersonalData.txt open question 1) stays open; build GDPR-style baseline: A) yes (rec.).
1. Open + merge the PRs for orchestrator/sprint-6, then sprint-7, then sprint-7b (stacked).
2. Run locally after merging sprint-6 and sprint-7 (needs dotnet-ef 8): dotnet ef migrations add InitialCreate -p Persistence/Mahyar.Persistence -s Api/Mahyar.Api -c MahyarDbContext -o Migrations ; dotnet ef migrations add InitialIdentity -p Infrastructure/Mahyar.Infrastructure -s Api/Mahyar.Api -c MahyarIdentityDbContext -o Identity/Migrations ; push.
3. Confirm F42-F46 (defaults stand otherwise).

## How to run a sprint here (lessons)
- Orchestrator tools are not in the synced skill folder: extract them from SKILL.md into /home/claude/orch/tools (D15).
- Sub-agents write into the clone; orchestrator reviews, commits, pushes; CI via https://api.github.com/repos/albertar95/MahyarApp/actions/runs?head_sha=<sha>, annotations and /actions/jobs/<id>/logs.
- Put "never call any tool whose name contains trigger, send_later, schedule or cron" in every launch prompt (no stray scheduled tasks this session).
- The 3-file limit splits domain-ctor work from persistence work; pin package versions (EF Core 8.0.11, Mvc.Testing 8.0.11).

## Tasks
Counts: accepted 67 (sprints 1-7c) / running 0 / blocked 0 / pending: T37 (owner).

## Metrics so far
Escalations: 0. Agent questions: 3. Minor fixes by orchestrator: 6 (D14, D19, D20, T21 using, D36). Stray scheduling calls: 4 (none since the ban line). Sprint 7b: 2 launches + 2 same-level revisions (D48, D49 were brief defects), 496,607 sub-agent tokens. Sprint 7c: 2 launches, 273,922 tokens, 7/7 first-try, 1 minor fix (D57).

## Files
ledger.md, decisions.md, roadmap.md (v2.0), task-board.md, reviews/T39-security-review.md, briefs/ (sprints 1-2), ../sprints.md.

## How to resume
Start a new session with the Orchestrator skill (v6.8 or later), attach the GitHub repo albertar95/MahyarApp, and say: "Resume from handover/orchestrator/handover.md and plan sprint 7d."
