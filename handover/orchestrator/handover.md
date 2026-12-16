# Handover - MahyarApp (orchestrator)
Prompt version: Orchestrator v6.8 - Last updated: 2026-11-16 15:20 Tehran - Mode: Auto (sub-agents, cloud clone) - Path: Full
Repo: https://github.com/albertar95/MahyarApp. Branches orchestrator/sprint-6 -> sprint-7 -> sprint-7b (holds 7b and 7c) are merged into master (PR #7, PR #8). CI builds every csproj and runs every Tests/*.csproj on .NET 8, now with a SQL Server service for the API E2E tests. No .NET SDK in the cloud session: CI is the validation; read results and job logs through the GitHub API (job logs are readable without a token).

## In one minute
Last time (2026-12-14, no orchestrator): sprint 8 (Personal Study, UC-12..UC-19) and the API v1 contract (Documentations/05-Phase4/2.api/openapi-v1.json, checked by a test) on branch sprint-8, migration AddPersonalStudy included. CI green: 335 tests (Api 26, Application 145, Domain 91, Infrastructure 44, Persistence 29).
Now:       sprint 8 is done: merged into master (PR #11), F73-F80 confirmed 2026-12-14. Sprint 9 is not started. The owner runs the API locally (Visual Studio, SQL Server 2017 instance, database made from the SQL scripts of the migrations; Swagger works).
Next:      sprint 9 (real Quran content). Needs OD4/OD5 and a production way to create an admin account (F46). Re-importing text can invalidate highlight offsets.

## Goal
Build the MahyarApp MVP backend (Quran companion, .NET 8, DDD): the 36 use cases in Documentations/04-Phase3/2.mvp/MvpScope.txt. Sprint list for the owner: handover/sprints.md.

## Where we are
Stop: sprint 7c checkpoint. Done: sprints 1-6, 7a, 7b, 7c. Remaining: sprints 8-13 (roadmap.md v2.0; sprint 7 split per D47).
Security review: handover/orchestrator/reviews/T39-security-review.md (S2-S5 Verified, S1 Unverified, rest Low/planned).

## Decisions that shape the remaining work
decisions.md D13-D57, F13-F65. Key: one branch + PR per sprint; owner makes EF migrations locally (D32); reading times read back as UTC (F42); E2E tests skip without ConnectionStrings__Mahyar; all test projects are in MahyarApp.sln; architecture tests enforce ADR-004 reference table; JWT key only from user-secrets; EF ctors marked "// EF Core materialisation only." approved (OD1).

## Waiting on the user
0. Nothing for sprint 8: F73-F80 confirmed 2026-12-14.
0b. Owner's local setup (2026-12-16): appsettings.json on master now holds the owner's local SQL Server connection string with the sa password (commit b2d8bb4). Move it to user-secrets or an environment variable, put the localdb string back, and change that password. The JWT key is in user-secrets (UserSecretsId added to Mahyar.Api.csproj); launchSettings.json was added (ports 58004/58005).
0c. No NuGet or PowerShell on the owner's PC: migrations reach their database as idempotent SQL scripts that CI builds on a temporary branch (sql-scripts, never merged): "dotnet ef migrations script --idempotent" for both contexts. Needed again for every new migration.
1. Done: sprints 6, 7a, 7b, 7c, 7d are on master; initial migrations and F42-F46, F66-F72 confirmed.
2. Before sprint 9: there is no production way to create an admin account (UC-48 is admin-only; only the E2E fixture does it, F46).

To change the API on purpose: run Tests/Mahyar.Api.Tests with UPDATE_OPENAPI=1 and commit the contract file.
Open (low), sprint 8: no rate limit on study writes; two devices editing one note overwrite each other silently (the rowversion only protects requests that overlap; a version field can be added later as optional); quota counts are not atomic.
Open (low), sprint 7d: failing deletions can hold back others (oldest 50 first); an export whose package cannot be saved stays pending; export request history is not in the export.

## How to run a sprint here (lessons)
- Orchestrator tools are not in the synced skill folder: extract them from SKILL.md into /home/claude/orch/tools (D15).
- Sub-agents write into the clone; orchestrator reviews, commits, pushes; CI via https://api.github.com/repos/albertar95/MahyarApp/actions/runs?head_sha=<sha>, annotations and /actions/jobs/<id>/logs.
- Put "never call any tool whose name contains trigger, send_later, schedule or cron" in every launch prompt (no stray scheduled tasks this session).
- The 3-file limit splits domain-ctor work from persistence work; pin package versions (EF Core 8.0.11, Mvc.Testing 8.0.11).

## Tasks
Counts: accepted 67 (sprints 1-7c) / running 0 / blocked 0 / pending: none (T37 done).

## Metrics so far
Escalations: 0. Agent questions: 3. Minor fixes by orchestrator: 6 (D14, D19, D20, T21 using, D36). Stray scheduling calls: 4 (none since the ban line). Sprint 7b: 2 launches + 2 same-level revisions (D48, D49 were brief defects), 496,607 sub-agent tokens. Sprint 7c: 2 launches, 273,922 tokens, 7/7 first-try, 1 minor fix (D57).

## Files
ledger.md, decisions.md, roadmap.md (v2.0), task-board.md, reviews/T39-security-review.md, briefs/ (sprints 1-2), ../sprints.md.

## How to resume
Start a new session with the Orchestrator skill (v6.8 or later), attach the GitHub repo albertar95/MahyarApp, and say: "Resume from handover/orchestrator/handover.md and plan sprint 7d."
