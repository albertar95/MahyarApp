# Handover - MahyarApp (orchestrator)
Prompt version: Orchestrator v6.8 - Last updated: 2026-11-16 15:20 Tehran - Mode: Auto (sub-agents, cloud clone) - Path: Full
Repo: https://github.com/albertar95/MahyarApp. Branches orchestrator/sprint-6 -> sprint-7 -> sprint-7b (holds 7b and 7c) are merged into master (PR #7, PR #8). CI builds every csproj and runs every Tests/*.csproj on .NET 8, now with a SQL Server service for the API E2E tests. No .NET SDK in the cloud session: CI is the validation; read results and job logs through the GitHub API (job logs are readable without a token).

## In one minute
Last time (2026-12-27, no orchestrator): sprint 12 on branch sprint-12: reading reminders UC-42 with in-app delivery UC-43 (background service), recitation catalogue UC-09 (no audio stored, no source registered yet), copy and share UC-10/11. Migrations AddReminders and AddRecitations; contract updated (additive).
Now:       sprint 12 is done on branch sprint-12; PR waits for the owner's OK to merge; F97-F100 and D74 wait for confirmation.
Next:      sprint 13: release readiness (security review, backup, logging, OD9 hosting decision, remaining MVP gaps).

## Goal
Build the MahyarApp MVP backend (Quran companion, .NET 8, DDD): the 36 use cases in Documentations/04-Phase3/2.mvp/MvpScope.txt. Sprint list for the owner: handover/sprints.md.

## Where we are
Stop: sprint 7c checkpoint. Done: sprints 1-6, 7a, 7b, 7c. Remaining: sprints 8-13 (roadmap.md v2.0; sprint 7 split per D47).
Security review: handover/orchestrator/reviews/T39-security-review.md (S2-S5 Verified, S1 Unverified, rest Low/planned).

## Decisions that shape the remaining work
decisions.md D13-D57, F13-F65. Key: one branch + PR per sprint; owner makes EF migrations locally (D32); reading times read back as UTC (F42); E2E tests skip without ConnectionStrings__Mahyar; all test projects are in MahyarApp.sln; architecture tests enforce ADR-004 reference table; JWT key only from user-secrets; EF ctors marked "// EF Core materialisation only." approved (OD1).

## Waiting on the user
0. Sprint 12: confirm F97-F100 and the merge of the sprint-12 PR. Owner: to play audio, get permission from a reciter or source and register it (POST /api/v1/content/recitations). Earlier (sprint 11 confirmed 2026-12-24): ask the rights holder for permission to use a Shia tafsir (sprint 10, D71). After the merge run the new SQL script and POST /api/v1/content/search/rebuild once. (Sprint 9 F81-F88 confirmed 2026-12-20.)
0b. appsettings.json on master holds the owner's local connection string (a dummy sa password, commit b2d8bb4); the owner said to leave it.
0c. No NuGet or PowerShell on the owner's PC: migrations reach their database as idempotent SQL scripts built by CI on a temporary branch (dotnet ef migrations script --idempotent, both contexts). Needed again after every new migration.
0d. QuranEnc terms were read from the translation page, not from a separate terms page; the owner should re-read them before the public release (Content/QuranSources/SOURCES.md). The app must show source, publisher and version of each translation (the API returns them).
1. Done: sprints 6 to 8 on master.

To change the API on purpose: run Tests/Mahyar.Api.Tests with UPDATE_OPENAPI=1 and commit the contract file.
Open (low): no rate limit on study writes; two devices editing one note overwrite each other silently; quota counts are not atomic; deletion processor can hold back others; a failed export package stays pending. Sprint 9: translation verse texts are only readable per surah or verse (no search yet); UC-07 loads all published translation entities per call.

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
