# MahyarApp – Handover

> **Outdated (2026-10-30 snapshot).** The current handover is `handover/orchestrator/handover.md`.

**Date:** 2026-10-30
**Repo path:** `E:\Dev\projects\MahyarApp`
**Remote:** https://github.com/albertar95/MahyarApp.git
**Current branch:** `home` (HEAD)
**Last commit:** `domain layer added` (local, on `home`)
**Other branches on origin:** `master`, `dpk`, `home`

---

## 1. What the project is

Mahyar is a Quran companion platform (Persian/Islamic context). The stated goal is to go beyond a Quran reader: *Read → Understand → Live*, with semantic search, a knowledge graph linking verses/Tafsir/Hadith/topics, reading and memorization plans, personal notes/reflections, and an AI assistant that cites authentic sources.

Source of truth for product intent is `Documentations/`, which follows a 12-phase roadmap (see `roadmap.md`).

## 2. Repository layout

| Folder | Contents | State |
|---|---|---|
| `Documentations/` | Phase 0–3 planning docs as `.txt` (vision, mission, personas, competitor analysis, value proposition, BMC, event storming, bounded contexts, entities, domain model, use cases) + `Mahyar.Documentation.csproj` | Phase 0–3 written. Phase 4+ folders do not exist yet. |
| `Domains/Mahyar.Domain/` | DDD domain model (.NET 8, C#) – 24 `.cs` files | Only real code in the repo. |
| `Applications/Mahyar.Application/` | `Mahyar.Application.csproj` only | Empty. |
| `MahyarApp.sln` | Solution with folders Src / Documentation / Test / Domain / Application / Infrastructure / Persistence / Api | Only Documentation, Domain and Application projects are actually attached. Infrastructure, Persistence, Api and Test are empty solution folders with no projects. |
| `.vs/`, `obj/`, `bin/` | Visual Studio artifacts | Should be ignored by git. |

## 3. Domain code that exists

- **Common:** `Entity<TId>` (equality by type+id, domain events list), `AggregateRoot<TId>` (`RaiseDomainEvent`), `ObjectValue`.
- **Identity:** `User` (aggregate; `Register`, `UpdateProfile`), `UserProfile`, `UserPreferences` (`Default(language)`), identity events. Auth deliberately excluded (UC-04).
- **QuranContent:** `Surah` (aggregate, id = `SurahNumber`; `Create`, internal `AddVerse`, internal `CorrectVerseText`, `GetVerse`), `Verse`, `RevelationInfo`.
- **Reading:** `ReadingPlan` (aggregate; `Create`, `UpdateGoal`, `Pause`, `Resume`, progress applied from sessions), `ReadingSession` (`Start`, `Pause`, `Resume`, `Complete`), `ReadingGoalAndProgress`, `ReadingRange`, reading events.
- **SharedKernel:** `DisplayName`, `Email`, `Language`, `TimeZoneId`, strongly typed IDs, `StructuralNumbers` (Juz/Hizb/Page/Ruku), `SurahNumber`, `VerseNumber`, `VerseReference`.

## 4. Conventions observed in the code

- Business rule comments reference use-case IDs (e.g. `UC-01`, `UC-21/22/25`). Keep this traceability.
- Aggregates have private constructors and static factories; state changes go through methods, which raise domain events where the use case says so.
- Canonical Quran text is mutated only through internal members, reserved for the admin import pipeline (UC-48, UC-52).
- Scheduling logic is meant to live in a Domain Service (`ReadingScheduleService`) called from the application layer. **That service does not exist yet.**
- Files use UTF-8 with BOM and CRLF line endings.

## 5. Not yet built

- Application layer (no use-case handlers, no DTOs, no read models).
- Infrastructure / Persistence (no EF Core context, no repositories, no migrations).
- API and any frontend.
- Test project (sln has a Test folder but no project).
- Bounded contexts from `Contextes.txt` / `ContextMap.txt` that have no code: Personal Study (Collection, Bookmark, Note, Highlight, Reflection), Learning, Memorization, Search & Discovery, AI Assistant, Notification, Community, Content Management, Knowledge (Translation, Tafsir, Hadith, Topic).

## 6. How to pick this up

1. Open `MahyarApp.sln` in Visual Studio 2022 (v17.13+) with the .NET 8 SDK installed.
2. Build `Mahyar.Domain`. (Not verified as part of this handover; run it first.)
3. Read `Documentations/04-Phase3/1.usecases/Usecase.txt` before touching any aggregate.
4. Start with the Application layer for one use case end to end (suggest UC-01 Register User) to establish the pattern before scaling.

## 7. Open questions for the owner

- Confirm whether `master`, `home` or `dpk` is the integration branch.
- Confirm whether the `dpk` branch relates to the Dpk.* projects in other repos (not this one).
- Decide persistence stack (EF Core on SQL Server is the likely default, but not documented).
- Decide auth provider (UC-04 says it must be external to Domain; choice not documented).

See `findings.md` for code and document issues, and `roadmap.md` for planned work.
