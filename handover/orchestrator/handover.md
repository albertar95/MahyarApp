# Handover - MahyarApp (orchestrator)
Prompt version: Orchestrator v6.8 - Last updated: 2026-11-16 08:40 Tehran (GitHub clone, branch orchestrator/sprint-3-4) -11-09 14:20 Tehran - Mode: Auto - Path: Full

## In one minute
Last time: sprint 2 ran. T06, T07, T17, T09, T10, T11 accepted and written to E:\ (backups in handover\orchestrator\backup-sprint2\). T08 (ReadingScheduleService) BLOCKED on Q1/Q2; its draft is only in the cloud copy (proj/), not on E:\.
Now:       sprint 3 running (D13-D16). Launch 3A (T08, T12, Haiku Medium) dispatched. CI green on sprint 1-2 code (33/33).
Next:      continue T08 with the answers (same level), then plan sprint 3 (M2, UC-01 walking skeleton) from the ADRs.

## Goal
Plan and run the next sprints of MahyarApp (Quran companion, .NET 8 DDD): M1 domain green, then M2 walking skeleton (UC-01).

## Where we are
Stop: sprint 2 checkpoint (stop 3). Sprint 1: 5/5 accepted (static). Sprint 2: 6/7 accepted, T08 blocked. Nothing compiled yet.

## Decisions that shape the remaining work
D2 finding #4 refuted. D3 no .NET SDK in cloud: user builds. D5 Q1-Q5 accepted (F1-F7). D6 .cs = BOM+LF, sln/csproj = BOM+CRLF. D8 sprint 2 has 7 tasks. D9 sprint 2 approved, F8 confirmed. D12 T08 blocked. F9-F12 pending.

## Waiting on the user
1. dotnet build + dotnet test results. 2. T08 Q1, Q2. 3. Confirm F9-F12 and ADR/UC flags (ADR-002 compensation instead of transaction, separate IdentityDbContext, Uc01RegisterUser naming, 30-day grace period). 4. Sprint 3 approval.

## Tasks
Counts: accepted 12 / blocked 1 (T08) / tentative 5 (sprint 3).

## Metrics so far
Questions asked: 5 - Flags: all name/comment-level, accepted - Escalations: 0 - First-try pass: 11/12 (T08 blocked, not failed) - Launches: 6, sub-agent tokens: 802,254

## Files
ledger.md, decisions.md, roadmap.md, task-board.md, briefs/ (launch files), T00/, backup-sprint1/, backup-sprint2/. T08 draft: cloud only, re-dispatch from briefs/launch-2B.md plus answers if the session is lost.

## How to resume
Start a new session with the Orchestrator skill (v6.8 or later).
Attach this file (and the state files, if you have them), then say: "Resume from the handover."
