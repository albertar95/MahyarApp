# Handover - MahyarApp (orchestrator)
Prompt version: Orchestrator v6.8 - Last updated: 2026-11-16 15:20 Tehran - Mode: Auto (sub-agents, cloud clone) - Path: Full
Repo: https://github.com/albertar95/MahyarApp. Branches orchestrator/sprint-6 -> sprint-7 -> sprint-7b (holds 7b and 7c) are merged into master (PR #7, PR #8). CI builds every csproj and runs every Tests/*.csproj on .NET 8, now with a SQL Server service for the API E2E tests. No .NET SDK in the cloud session: CI is the validation; read results and job logs through the GitHub API (job logs are readable without a token).

## In one minute
Last time (2026-12-13, no orchestrator): sprint 7d (UC-55 Export My Data, UC-56 Delete My Account) merged into master (PR #10), migration AddAccountDeletionAndDataExport included. CI green on f7450ee: 316 tests (Api 21, Application 131, Domain 91, Infrastructure 44, Persistence 29). E2E tests now apply the real migrations.
Now:       sprint 7d is done; sprint 8 is not started.
Next:      sprint 8 (Personal Study). It must register an IPersonalDataSection so that UC-55 exports and UC-56 deletes collections, bookmarks, notes and highlights.

## Goal
Build the MahyarApp MVP backend (Quran companion, .NET 8, DDD): the 36 use cases in Documentations/04-Phase3/2.mvp/MvpScope.txt. Sprint list for the owner: handover/sprints.md.

## Where we are
Stop: sprint 7c checkpoint. Done: sprints 1-6, 7a, 7b, 7c. Remaining: sprints 8-13 (roadmap.md v2.0; sprint 7 split per D47).
Security review: handover/orchestrator/reviews/T39-security-review.md (S2-S5 Verified, S1 Unverified, rest Low/planned).

## Decisions that shape the remaining work
decisions.md D13-D57, F13-F65. Key: one branch + PR per sprint; owner makes EF migrations locally (D32); reading times read back as UTC (F42); E2E tests skip without ConnectionStrings__Mahyar; all test projects are in MahyarApp.sln; architecture tests enforce ADR-004 reference table; JWT key only from user-secrets; EF ctors marked "// EF Core materialisation only." approved (OD1).

## Waiting on the user
0. Nothing: F66-F72 confirmed 2026-12-13.
1. Done: sprints 6, 7a, 7b, 7c are on master.
2. Done 2026-12-13 (T37): initial EF migrations for both contexts are in the repo; CI fails on model changes without a migration.
3. Done 2026-12-13: owner confirmed F42-F46.
4. Before sprint 9: there is no production way to create an admin account (UC-48 is admin-only; only the E2E fixture does it, F46).

Open from the 7d review (low): failing deletions can hold back others (oldest 50 first, first run one interval after start); an export whose package cannot be saved stays pending; export request history is not in the export.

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
