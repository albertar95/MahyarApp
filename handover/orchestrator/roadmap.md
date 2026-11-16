# Sprint roadmap – MahyarApp (v2.0, 2026-11-16, replanned from the risk review)
History: v1.0 (sprints 1-2) and v1.1 (D23) are in git history of this file.
Done: sprints 1-5 (domain, UC-01, UC-04, UC-05..07, UC-48, UC-21..25 Application+API, Personal Study domain).

## Planning rules (new in v2.0)
- P1 Risk first: anything that can stop the app from starting, lose data or weaken security goes before new features.
- P2 Vertical slices only: a use case is "done" only with Domain + Application + Persistence + API + tests + an end-to-end (E2E) step in CI. No more half-built slices.
- P3 Every sprint ends with CI green (unit + E2E on SQL Server) and a merged PR to master. Small PRs, one per sprint.
- P4 Decisions one sprint ahead: each sprint carries a short "spike/ADR" task for the next sprint's open technical choice, and owner decisions are asked before the sprint that needs them.
- P5 Security-sensitive work (auth, tokens, admin, personal data) gets an independent Sonnet review task.
- P6 One fresh session per sprint, resumed from handover.md. Sub-agents are banned from scheduling tools; checked after every launch.
- P7 Max 6 tasks per sprint.

## Owner decisions (answered 2026-11-16, D27: all recommendations accepted; OD4 and OD8 options at their sprint)
| ID | Decision | Needed by |
|---|---|---|
| OD1 | EF constructors on ReadingPlan/ReadingSession, and the same pattern for later domain classes without asking (APPROVED D27) | Sprint 6 |
| OD2 | UC-55/UC-56 (personal data export/delete) in MVP? | Sprint 7 |
| OD3 | Breached-password check: local list (no external call) or HIBP k-anonymity API (external service) | Sprint 7 |
| OD4 | Real Quran text source + licence (e.g. Tanzil) and translation sources + licences | Sprint 9 |
| OD5 | Content review: one admin or two-person (author + reviewer) | Sprint 9 |
| OD6 | Search engine: SQL Server Full-Text vs separate engine | Sprint 11 (spike in 10) |
| OD7 | Reminder delivery channel (push / email / in-app) and background job host | Sprint 12 (spike in 11) |
| OD8 | Recitation audio source/licence and hosting | Sprint 12 |
| OD9 | Hosting target (F12) and environments | Sprint 13 (start pipeline earlier if known) |
| OD10 | Client app (web/mobile): separate project, timing | any time; API contract frozen after sprint 8 |

## Sprint 6 – Stabilise and prove it runs (cost: Medium, 3 launches)
- T32 Reading persistence (ReadingPlan/ReadingSession mapping, repositories, IReadingProgressQueries) – fixes the Development startup failure (unregistered dependencies) | Sonnet Medium | Ask-first | needs OD1
- T34 Reading persistence tests (InMemory + model) | Haiku Medium
- T35 E2E test project (WebApplicationFactory) on a SQL Server service container in CI: register -> login -> admin import fixture -> read surah -> create plan -> session -> progress; 401/403 checks; app-start test (DI ValidateOnBuild) | Sonnet Medium
- T37 Initial EF migrations for both contexts + CI check "no pending model changes" (dotnet ef) | Haiku Medium
- T38 Architecture tests (ADR-004 layer references, no InternalsVisibleTo, no EF/ASP.NET in Domain/Application) | Haiku Low
- T39 Independent security review of UC-01/UC-04/JWT/admin code (T19, T27, T28) -> findings file | Sonnet Medium
Exit: CI unit + E2E green; PR orchestrator/sprint-3-4 merged to master.

## Sprint 7 – Identity hardening (before any client uses the API)
- Refresh tokens with rotation and reuse detection (30-day / 90-day per ADR-002), logout/revoke all
- Login rate limiting + lockout E2E; breached-password check (OD3)
- UC-02 Update Profile, UC-03 Update Preferences (full slices)
- Clean-up job for accounts left disabled by failed UC-01 compensation (ADR-002 grace period)
- UC-55/UC-56 if OD2 = yes; fixes from the T39 review
- Spike: Personal Study persistence details (none expected) / translation model draft for sprint 9

## Sprint 8 – Personal Study vertical (UC-12..UC-19)
- Collections + bookmarks (UC-12..15) slice; notes (UC-16..18) slice; highlights (UC-19, offsets checked against verse text) slice
- Persistence + tests, API + E2E
- Freeze API v1 contract (OpenAPI document committed) for client work (OD10)

## Sprint 9 – Real content and translations
- Import the licensed Quran text (OD4) through UC-48, verify checksum against source
- Translation domain + UC-49 Publish Translation with review (UC-51, OD5) + UC-08 Select Translation + UC-36 View Translation; UC-07 returns translations
- F27 fix: clear "Quran content not imported" error in UC-21

## Sprint 10 – Tafsir and content governance
- UC-50 Publish Tafsir, UC-37 View Tafsir
- UC-52 Update Content (canonical correction path with audit, the only way to change imported text)
- UC-51 Review Content completed for all content types
- Spike/ADR-005: search engine and Arabic/Persian text normalisation (OD6)

## Sprint 11 – Search
- UC-53 Index Quran Content (rebuild + incremental after UC-52)
- UC-32 Keyword Search (Arabic and translation text, normalised), UC-34 Search by Topic (MVP part)
- Spike/ADR-006: background jobs and reminder delivery (OD7)

## Sprint 12 – Reminders, recitation, sharing
- UC-42 Create Reading Reminder, UC-43 Deliver Reminder (background worker, user time zone)
- UC-09 Play Recitation (audio metadata/URLs, OD8)
- UC-10 Copy Verse, UC-11 Share Verse (formatted text + share link)

## Sprint 13 – Release readiness
- Localised problem titles fa/en (F22), health checks, structured logging, metrics
- Deployment pipeline to the chosen host (OD9), secrets in the host store, backups
- Load test on Quran read endpoints; final independent security review; owner acceptance against MvpScope.txt (36 use cases traceability table)

Total remaining: 8 sprints (6-13). Sprints 9-12 can swap order if a licence or decision is late; 6-8 should not.
