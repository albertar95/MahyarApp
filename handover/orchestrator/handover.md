# Handover - MahyarApp (orchestrator)
Prompt version: Orchestrator v6.8 - Last updated: 2026-11-16 14:00 Tehran - Mode: Auto (sub-agents, cloud clone) - Path: Full
Repo: https://github.com/albertar95/MahyarApp. Sprint 6 is on branch orchestrator/sprint-6 (CI green, not merged yet). CI builds every csproj and runs every Tests/*.csproj on .NET 8, now with a SQL Server service for the API E2E tests. No .NET SDK in the cloud session: CI is the validation; read results and job logs through the GitHub API (job logs are readable without a token).

## In one minute
Last time: sprint 6 finished: reading persistence (Development start-up fixed), EF ctors, architecture tests, persistence tests, API E2E on SQL Server, security review (16 findings, 5 Medium).
Now:       waiting for the owner to (1) open and merge the PR for orchestrator/sprint-6, (2) create the initial migrations locally (D32), (3) confirm F42-F46.
Next:      new session -> after merge, branch orchestrator/sprint-7 from master -> add CI "no pending model changes" check once migrations exist -> plan sprint 7 (identity hardening + T39 fixes S1-S5), see roadmap.md.

## Goal
Build the MahyarApp MVP backend (Quran companion, .NET 8, DDD): the 36 use cases in Documentations/04-Phase3/2.mvp/MvpScope.txt. Sprint list for the owner: handover/sprints.md.

## Where we are
Stop: sprint 6 checkpoint. Done: sprints 1-6. Remaining: sprints 7-13 (roadmap.md v2.0).
Security review: handover/orchestrator/reviews/T39-security-review.md (S2-S5 Verified, S1 Unverified, rest Low/planned).

## Decisions that shape the remaining work
decisions.md D13-D39, F13-F46. Key: one branch + PR per sprint; owner makes EF migrations locally (D32); reading times read back as UTC (F42); E2E tests skip without ConnectionStrings__Mahyar; architecture tests enforce ADR-004 reference table; JWT key only from user-secrets; EF ctors marked "// EF Core materialisation only." approved (OD1).

## Waiting on the user
1. Open + merge the PR for orchestrator/sprint-6.
2. Run locally after merge (needs dotnet-ef 8): dotnet ef migrations add InitialCreate -p Persistence/Mahyar.Persistence -s Api/Mahyar.Api -c MahyarDbContext -o Migrations ; dotnet ef migrations add InitialIdentity -p Infrastructure/Mahyar.Infrastructure -s Api/Mahyar.Api -c MahyarIdentityDbContext -o Identity/Migrations ; push.
3. Confirm F42-F46 (defaults stand otherwise).

## How to run a sprint here (lessons)
- Orchestrator tools are not in the synced skill folder: extract them from SKILL.md into /home/claude/orch/tools (D15).
- Sub-agents write into the clone; orchestrator reviews, commits, pushes; CI via https://api.github.com/repos/albertar95/MahyarApp/actions/runs?head_sha=<sha>, annotations and /actions/jobs/<id>/logs.
- Put "never call any tool whose name contains trigger, send_later, schedule or cron" in every launch prompt (no stray scheduled tasks this session).
- The 3-file limit splits domain-ctor work from persistence work; pin package versions (EF Core 8.0.11, Mvc.Testing 8.0.11).

## Tasks
Counts: accepted 48 (sprints 1-6) / running 0 / blocked 0 / pending: T37 (owner).

## Metrics so far
Escalations: 0. Agent questions: 3. Minor fixes by orchestrator: 5 (D14, D19, D20, T21 using, D36). Stray scheduling calls: 4 (none since the ban line). Sprint 6 (this session): 4 launches, 617,092 sub-agent tokens.

## Files
ledger.md, decisions.md, roadmap.md (v2.0), task-board.md, reviews/T39-security-review.md, briefs/ (sprints 1-2), ../sprints.md.

## How to resume
Start a new session with the Orchestrator skill (v6.8 or later), attach the GitHub repo albertar95/MahyarApp, and say: "Resume from handover/orchestrator/handover.md and run sprint 7."
