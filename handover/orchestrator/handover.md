# Handover - MahyarApp (orchestrator)
Prompt version: Orchestrator v6.8 - Last updated: 2026-11-16 ~12:30 Tehran - Mode: Auto (sub-agents) - Path: Full
Repo: https://github.com/albertar95/MahyarApp, working branch `orchestrator/sprint-3-4` (PR to master not opened yet). CI: .github/workflows/build.yml builds every csproj and runs every Tests/*.csproj (D13, D18).

## In one minute
Last time: sprints 3, 4 and 5 done and green in CI (UC-01 register, UC-04 login + JWT, UC-05..07 Quran reading, UC-48 import, UC-21..25 Application slice).
Now:       sprint 6 in progress. T36 (Personal Study domain) and T33 (reading endpoints) are written in the working tree, static checks pass, NOT yet committed or CI-checked (Bash tool was unavailable). T32 waits on the owner (EF constructors on ReadingPlan/ReadingSession).
Next:      commit T36 + T33, read CI; after the owner's answer dispatch T32 (reading persistence, Sonnet), then T34 (reading persistence tests) and T35 (CI smoke test on SQL Server); sprint 6 checkpoint; open the PR.

## Goal
Run the next sprints of MahyarApp (Quran companion, .NET 8 DDD). Owner asked (D17) for sprint 3 + three more sprints (4, 5, 6) with recommended defaults.

## Where we are
Sprint 3: T08, T12, T13, T14, T15, T19 accepted. Sprint 4: T20-T25 accepted. Sprint 5: T26-T31 accepted. Sprint 6: T36, T33 pending commit; T32, T34, T35 to do.
Roadmap v1.1 (D23): sprint 6 = reading persistence + API + CI smoke test + Personal Study domain; bookmark/note/highlight Application + API slices move to sprint 7.

## Decisions that shape the remaining work
See decisions.md D13-D25, F13-F36. Key: branch + PR workflow; CI is the validation; ASP.NET Identity in schema auth; compensation in UC-01; Quran import only creates new surahs; Quran reading anonymous; API protected by default; JWT key only from user-secrets (Jwt:SigningKey); access tokens only (refresh later, F29).

## Waiting on the user
1. EF constructors on ReadingPlan.cs / ReadingSession.cs (A: yes and same pattern later without asking, recommended).
2. Defaults to confirm at the sprint 6 checkpoint: F27, F28-F36.

## Tasks
Accepted: sprints 1-5 (35 tasks incl. sprint 1-2). Pending: T36, T33 (review/commit), T32, T34, T35.

## Metrics so far
Tests in CI after sprint 5: Domain 56+, Application ~70, Persistence 14, Infrastructure 6+. Escalations: 0. Questions from agents: T12 1, T28 2. Stray scheduling-tool calls by agents: 4 (all one-shot reminders spent or read-only).

## Files
ledger.md, decisions.md, roadmap.md, task-board.md, briefs/ (sprint 1-2). Sprint 3-6 briefs and agent returns live in the cloud session only (/home/claude/orch); re-create from decisions.md if the session is lost.

## How to resume
Start a new session with the Orchestrator skill (v6.8 or later), attach the GitHub repo, and say: "Resume from handover/orchestrator/handover.md on branch orchestrator/sprint-3-4."
