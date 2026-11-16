# MahyarApp – Findings

Scope: static read of the staged files in `Documentations/` and `Domains/Mahyar.Domain/`, plus git metadata. The solution was **not built or run**.

## A. Repository and structure

1. **Only the domain layer has code.** 24 `.cs` files under `Domains/Mahyar.Domain`. `Mahyar.Application` has a csproj and no source. Infrastructure, Persistence, Api and Test appear in the sln only as empty folders.
2. **No tests.** There is no test project, so no aggregate invariants are verified automatically.
3. **Planning is ahead of code.** Phases 0–3 are documented; Phase 4 (Architecture) onward has no folders or artifacts.
4. **Dangling references.** `Surah.cs` cites `UC-48` and `UC-52` for admin import. `Usecase.txt` defines `UC-01` through `UC-47` only. Either the file is incomplete or those references are stale.
5. **Git hygiene.** `.vs/`, `obj/` and `bin/` are present in the working tree. Confirm `.gitignore` covers them; the tree shows `.vs/` and `obj/` folders with cache files.
6. **Branch confusion.** HEAD is `home`, which was created from `master` by fast-forward. `origin/dpk` exists with no local counterpart. Commit `domain layer added` is local and its push status is unknown.

## B. Domain model

7. **`ReadingPlan.Pause()` and `Resume()` raise no domain events**, while `Create` and `UpdateGoal` do. Other state changes are therefore silent to subscribers. Decide whether pause/resume should emit `ReadingPlanPaused` / `ReadingPlanResumed`.
8. **`ReadingPlan.Resume()` only guards against `Completed`.** A plan in `Cancelled` status could be resumed back to `Active`. No `Cancel()` method was found, so either add one with a matching guard or make `Resume()` accept only `Paused`.
9. **Schedule recalculation is outside the aggregate by design.** `UpdateGoal` trusts the caller to supply a valid goal. Any invariant about the schedule (for example, goal fits between start and end dates) is therefore not enforced in the domain. Make sure `ReadingScheduleService` is written to enforce it, or move the check into `ReadingGoal` itself.
10. **`Entity<TId>.Equals` requires identical runtime type.** That is correct for aggregates, but it will also make an entity unequal to a proxy or derived instance. Acceptable now; revisit if EF Core lazy-loading proxies are enabled.
11. **Canonical text is protected by `internal` mutators only.** Any other assembly in the same solution with `InternalsVisibleTo` could alter Quran text. Confirm `InternalsVisibleTo` is never added for the Application project, or move the import path into a dedicated assembly.
12. **Documentation drift.** `Entities.txt` names a `Juz`, `Hizb`, `Page` and `Ruku` as separate entities in the Quran Content context, but `StructuralNumbers.cs` treats them as value objects. Pick one and update the other.

## C. Product and planning documents

13. **Strategy is coherent but broad.** `Roadmap.txt` lists 13 phases from Vision to Growth. Scope in `Usecase.txt` spans many bounded contexts. For an MVP, the MVP-priority use cases (marked `Priority: MVP`) should be the only ones in the first build.
14. **AI scope is undefined.** The value proposition promises an AI assistant with "authentic references" and a knowledge graph, but no use case or entity defines how citations are sourced, validated or versioned. This is a high-risk area for a religious product and needs a dedicated spec before Phase 4.
15. **Content licensing is not addressed.** Translations and Tafsir sources are named as "approved sources" (UC-08) but no list of sources, licences or permissions exists in the repo.
16. **Language.** Some documents are in English, the app is Persian-oriented, and the Quran text is Arabic. There is no document covering RTL layout, Persian/Arabic text handling or the locale strategy.

## D. Security and compliance

17. **Auth is deferred but unplaced.** UC-04 says login is handled by identity infrastructure. No identity provider is chosen, and no infrastructure project exists to hold it.
18. **Personal data.** `User` holds `Email` and profile data. No data retention, export or deletion requirement appears in the use cases. Add GDPR-style rights (or the Iranian equivalent, once confirmed) to Phase 3.

## E. Suggested immediate actions

- Add a test project and cover the four aggregates (`User`, `Surah`, `ReadingPlan`, `ReadingSession`) with invariant tests. Items 7, 8 and 9 are the first targets.
- Resolve the UC-48/UC-52 reference (item 4).
- Confirm branch strategy and push status of `home` (item 6).
