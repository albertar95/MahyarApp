# Handover - MahyarApp (orchestrator)
Prompt version: Orchestrator v6.8 - Last updated: 2026-11-16 15:00 Tehran - Mode: Auto (sub-agents, cloud clone) - Path: Full
Repo: https://github.com/albertar95/MahyarApp. Branches orchestrator/sprint-6 -> sprint-7 -> sprint-7b are stacked, all CI green, none merged yet. CI builds every csproj and runs every Tests/*.csproj on .NET 8, now with a SQL Server service for the API E2E tests. No .NET SDK in the cloud session: CI is the validation; read results and job logs through the GitHub API (job logs are readable without a token).

## In one minute
Last time: sprint 7b done on branch orchestrator/sprint-7b (stacked on sprint-7, which is stacked on sprint-6): UC-02/UC-03 slices + PUT /api/v1/users/me/profile and /preferences, common-password check (SecLists 10k, embedded), S1 (lost-update retry with ReloadAsync) and S2 (dummy hash) login fixes; CI green on 29e59ec, 272 tests (Api 18, Application 104, Domain 85, Infrastructure 37, Persistence 28).
Now:       stopped at the sprint 7b checkpoint.
Next:      new session -> sprint 7c (S3 compensation removes the User + hourly clean-up of disabled accounts older than 24 h; needs MahyarAccount.CreatedAtUtc), then 7d (UC-55/56 with D46 numbers).

## Goal
Build the MahyarApp MVP backend (Quran companion, .NET 8, DDD): the 36 use cases in Documentations/04-Phase3/2.mvp/MvpScope.txt. Sprint list for the owner: handover/sprints.md.

## Where we are
Stop: sprint 7b checkpoint. Done: sprints 1-6, 7a, 7b. Remaining: 7c, 7d, sprints 8-13 (roadmap.md v2.0; sprint 7 split per D47).
Security review: handover/orchestrator/reviews/T39-security-review.md (S2-S5 Verified, S1 Unverified, rest Low/planned).

## Decisions that shape the remaining work
decisions.md D13-D52, F13-F61. Key: one branch + PR per sprint; owner makes EF migrations locally (D32); reading times read back as UTC (F42); E2E tests skip without ConnectionStrings__Mahyar; architecture tests enforce ADR-004 reference table; JWT key only from user-secrets; EF ctors marked "// EF Core materialisation only." approved (OD1).

## Waiting on the user
0. Approve the sprint 7c plan (see checkpoint message / task-board).
1. Open + merge the PRs for orchestrator/sprint-6, then sprint-7, then sprint-7b (stacked).
2. Run locally after merging sprint-6 and sprint-7 (needs dotnet-ef 8): dotnet ef migrations add InitialCreate -p Persistence/Mahyar.Persistence -s Api/Mahyar.Api -c MahyarDbContext -o Migrations ; dotnet ef migrations add InitialIdentity -p Infrastructure/Mahyar.Infrastructure -s Api/Mahyar.Api -c MahyarIdentityDbContext -o Identity/Migrations ; push.
3. Confirm F42-F46 (defaults stand otherwise).

## How to run a sprint here (lessons)
- Orchestrator tools are not in the synced skill folder: extract them from SKILL.md into /home/claude/orch/tools (D15).
- Sub-agents write into the clone; orchestrator reviews, commits, pushes; CI via https://api.github.com/repos/albertar95/MahyarApp/actions/runs?head_sha=<sha>, annotations and /actions/jobs/<id>/logs.
- Put "never call any tool whose name contains trigger, send_later, schedule or cron" in every launch prompt (no stray scheduled tasks this session).
- The 3-file limit splits domain-ctor work from persistence work; pin package versions (EF Core 8.0.11, Mvc.Testing 8.0.11).

## Tasks
Counts: accepted 60 (sprints 1-7b) / running 0 / blocked 0 / pending: T37 (owner).

## Metrics so far
Escalations: 0. Agent questions: 3. Minor fixes by orchestrator: 5 (D14, D19, D20, T21 using, D36). Stray scheduling calls: 4 (none since the ban line). Sprint 7b: 2 launches + 2 same-level revisions (D48, D49 were brief defects), 496,607 sub-agent tokens.

## Files
ledger.md, decisions.md, roadmap.md (v2.0), task-board.md, reviews/T39-security-review.md, briefs/ (sprints 1-2), ../sprints.md.

## How to resume
Start a new session with the Orchestrator skill (v6.8 or later), attach the GitHub repo albertar95/MahyarApp, and say: "Resume from handover/orchestrator/handover.md and run sprint 7c."
