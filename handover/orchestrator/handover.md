# Handover - MahyarApp (orchestrator)
Prompt version: Orchestrator v6.8 - Last updated: 2026-11-16 13:15 Tehran - Mode: Auto (sub-agents, cloud clone) - Path: Full
Repo: https://github.com/albertar95/MahyarApp. All work up to sprint 6 (part) is merged to master (D28). CI: .github/workflows/build.yml builds every csproj and runs every Tests/*.csproj on .NET 8 (D13, D18). No .NET SDK in the cloud session: CI is the validation; read results through the GitHub API.

## In one minute
Last time: sprints 3-5 done and green; sprint 6 started (T36 Personal Study domain, T33 reading endpoints, both green). Risk review -> roadmap v2.0 approved with owner decisions OD1-OD10 (D26, D27). Branch merged to master.
Now:       stopped before the rest of sprint 6.
Next:      new session -> create branch orchestrator/sprint-6 from master -> dispatch T32 (reading persistence, Sonnet Medium, Ask-first; EF constructors on ReadingPlan/ReadingSession approved by OD1), then T34, T35, T37, T38, T39 as in roadmap.md -> CI green -> PR -> merge.

## Goal
Build the MahyarApp MVP backend (Quran companion, .NET 8, DDD): the 36 use cases in Documentations/04-Phase3/2.mvp/MvpScope.txt. Sprint list for the owner: handover/sprints.md.

## Where we are
Done: sprints 1-5 and part of sprint 6. Remaining: sprints 6 (rest) to 13, see roadmap.md v2.0.
Known issue (top priority): in Development the API fails at start-up, because reading handlers depend on IReadingPlanRepository / IReadingSessionRepository / IReadingProgressQueries, which are not registered until T32.

## Decisions that shape the remaining work
decisions.md D13-D28, F13-F36. Key: one branch + PR per sprint, merged when CI is green; ASP.NET Identity in schema auth, compensation in UC-01; Quran import only creates new surahs, corrections only through UC-52; Quran reading anonymous, everything else authenticated by default; JWT key only from user-secrets (Jwt:SigningKey); access tokens only until sprint 7; EF constructors marked "// EF Core materialisation only." are approved for domain classes (OD1).

## Waiting on the user
Nothing for sprint 6. Defaults F27-F36 stand unless the owner objects. OD4 (Quran/translation sources) at sprint 9 and OD8 (recitation audio) at sprint 12: give options then.

## How to run a sprint here (lessons)
- Clone the repo into the cloud workspace, work on a sprint branch, sub-agents write into the clone; the orchestrator reviews, commits and pushes; CI result via https://api.github.com/repos/albertar95/MahyarApp/actions/runs?head_sha=<sha> and check-run annotations.
- Briefs: standard rules block + TASK part; validation = static check script + CI. Put "never call any tool whose name contains trigger, send_later, schedule or cron" in every launch prompt (Haiku agents created 4 stray one-shot reminders before this was added).
- Pin package versions (EF Core 8.0.11, Identity 8.0.11, JwtBearer 8.0.11, JsonWebTokens 7.1.2, Swashbuckle 6.9.0).

## Metrics so far
Tasks accepted: 41 (sprints 1-6 part). Escalations: 0. Agent questions: 3 (T12, T28 x2). Minor fixes by orchestrator: 4 (D14, D19, D20, T21 using). Stray scheduling calls by agents: 4.

## Files
ledger.md, decisions.md, roadmap.md (v2.0), task-board.md, briefs/ (sprints 1-2 only; later briefs lived in the cloud session), ../sprints.md (owner-facing sprint list).

## How to resume
Start a new session with the Orchestrator skill (v6.8 or later), attach the GitHub repo albertar95/MahyarApp, and say: "Resume from handover/orchestrator/handover.md and run sprint 6."
