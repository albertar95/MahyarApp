# MahyarApp – Remaining sprints
Source: handover/orchestrator/roadmap.md (v2.0, approved by the owner 2026-11-16, D27). Last updated: 2026-11-16.

## Done
| Sprint | Result |
|---|---|
| 1-2 | Domain model (Identity, Quran content, Reading) and domain tests |
| 3 | UC-01 Register (Application, Persistence, ASP.NET Identity, API), ReadingScheduleService |
| 4 | UC-05..07 Quran reading (anonymous API), UC-48 import pipeline, Quran persistence |
| 5 | UC-04 Login + JWT, protected-by-default API, UC-48 admin endpoint, UC-21..25 Application + API |
| 6 (part) | Personal Study domain (Collection/Bookmark, Note, Highlight), reading endpoints |

## Rules for every remaining sprint
- Risk first: start-up failures, data loss and security before new features.
- A use case is done only with Domain + Application + Persistence + API + tests + an end-to-end step in CI.
- Each sprint ends with CI green (unit + E2E on SQL Server) and a PR merged to master.
- Technical choices for the next sprint are settled one sprint ahead (spike/ADR task).
- Security-sensitive work gets an independent review.
- One new session per sprint, resumed from handover/orchestrator/handover.md.
- At most 6 tasks per sprint.

## Remaining sprints
| Sprint | Goal | Main tasks | Owner input |
|---|---|---|---|
| 6 | Stabilise and prove it runs | T32 reading persistence (fixes the Development start-up failure), T34 its tests, T35 E2E tests on SQL Server in CI, T37 initial EF migrations + "no pending model changes" check, T38 architecture tests, T39 independent security review | none (OD1 approved) |
| 7 | Identity hardening | refresh tokens with rotation and reuse detection, logout/revoke, login rate limiting, breached-password check (local list), UC-02 Update Profile, UC-03 Update Preferences, clean-up of accounts left disabled, UC-55/UC-56 personal data export/delete, fixes from the T39 review | none |
| 8 | Personal Study, full slices | UC-12..15 collections and bookmarks, UC-16..18 notes, UC-19 highlights (Application, Persistence, API, E2E); freeze API v1 (OpenAPI committed) for the client | none |
| 9 | Real content and translations | import the licensed Quran text via UC-48, translation model, UC-49 Publish Translation with two-person review (UC-51), UC-08 Select Translation, UC-36 View Translation, translations in UC-07, F27 fix | OD4: choose Quran and translation sources (options given at sprint start) |
| 10 | Tafsir and content governance | UC-50 Publish Tafsir, UC-37 View Tafsir, UC-52 Update Content (audited correction path), UC-51 for all content; spike: SQL Server Full-Text and Arabic/Persian normalisation | none |
| 11 | Search | UC-53 Index Quran Content, UC-32 Keyword Search, UC-34 Search by Topic (MVP part); spike: background jobs and in-app reminders | none |
| 12 | Reminders, recitation, sharing | UC-42 Create Reading Reminder, UC-43 Deliver Reminder (in-app first), UC-09 Play Recitation, UC-10 Copy Verse, UC-11 Share Verse | OD8: choose recitation audio source (options given at sprint start) |
| 13 | Release readiness | fa/en error titles, health checks, logging and metrics, deployment pipeline, load test, final security review, acceptance against all 36 MVP use cases | OD9: hosting target |

Sprints 9-12 may swap order if a source or licence decision is late; sprints 6-8 keep their order.
Client app (web/mobile): separate project, after sprint 8 (OD10).

## Owner decisions (D27)
| ID | Decision | Status |
|---|---|---|
| OD1 | EF Core private constructors on domain classes (marked pattern) | Approved |
| OD2 | UC-55/UC-56 in MVP | Approved |
| OD3 | Breached-password check with a local list, no external call | Approved |
| OD4 | Quran text and translation sources/licences | Options at sprint 9 |
| OD5 | Two-person content review | Approved |
| OD6 | SQL Server Full-Text for search | Approved |
| OD7 | In-app reminders first, push later | Approved |
| OD8 | Recitation audio source/licence | Options at sprint 12 |
| OD9 | Hosting target | Later (sprint 13) |
| OD10 | Client app as a separate project after sprint 8 | Approved |
