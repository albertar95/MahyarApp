# Task board – MahyarApp

| Task | Name | Sprint | Level planned / actual | Status | Notes |
|---|---|---|---|---|---|
| T00 | Use-case and domain inventory | 0 | Haiku Medium / Haiku Medium | Accepted | 54 UCs; finding #4 refuted |
| T01 | Test project + sln entry | 1 | Haiku Medium / Haiku Medium | Accepted | GUID 77F87412-0439-4CAC-9CA7-F82C0F4CC438; flags were names only |
| T02 | ReadingPlan guards/events/deadline | 1 | Haiku Medium / Haiku Medium | Accepted | EnsureNotCompleted renamed EnsureModifiable |
| T03 | ReadingGoal validation | 1 | Haiku Medium / Haiku Medium | Accepted | |
| T04 | Reading tests | 1 | Haiku Medium / Haiku Medium | Accepted (static) | 22 tests; APIs verified against signatures |
| T05 | User/Surah tests + InternalsVisibleTo | 1 | Haiku Medium / Haiku Medium | Accepted (static) | needs your dotnet test |
| T06 | MVP scope freeze | 2 | Haiku Low / Haiku Low | Accepted | 36 UCs |
| T07 | Entities.txt drift fix | 2 | Haiku Low / Haiku Low | Accepted | check bug was mine (Type B, D10) |
| T17 | Session completion-time guard | 2 | Haiku Low / Haiku Low | Accepted (static) | +1 test |
| T08 | ReadingScheduleService | 3 | Haiku Medium / Haiku Medium | Accepted (CI) | re-dispatched with F14/F15; 15 tests; flags F1-F4 naming/order only |
| T09 | ADR-001, ADR-002 | 2 | Sonnet Medium / Sonnet Medium | Accepted, flags to confirm | minor fix D11 |
| T10 | ADR-003, ADR-004 | 2 | Sonnet Medium / Sonnet Medium | Accepted, flags to confirm | |
| T11 | Personal-data UCs 55/56 | 2 | Sonnet Medium / Sonnet Medium | Accepted, flags to confirm | |
| T12 | Application pattern + UC-01 handler | 3 | Haiku Medium / Haiku Medium | Accepted (CI) | 1 question answered (F19) |
| T19 | Infrastructure identity (AccountGateway) | 3 | Sonnet Medium / Sonnet Medium | Accepted (CI) | new task, D16 |
| T15 | Application tests | 3 | Haiku Medium / Haiku Medium | Accepted (CI) | 19 tests; agent created a stray one-shot reminder (fired, spent) |
| T13 | Persistence (DbContext, User mapping, UoW) | 3 | Sonnet Medium / Sonnet Medium | Accepted (CI) + minor fix D19 | EF ctors on User/UserProfile (D17) |
| T14 | Api + Persistence tests + sln (absorbs T16) | 3 | Haiku Medium / Haiku Medium | Accepted (CI) | 5 tests; F1 malformed JSON -> 500, fix in sprint 4; agent called list_triggers (read-only) |

## Launches
| Launch | Tasks | Level | Tokens | Duration |
|---|---|---|---|---|
| L0 | T00 | Haiku Medium | 123,622 | 97 s |
| 1A | T01-T03 | Haiku Medium | 121,945 | 87 s |
| 1B | T04-T05 | Haiku Medium | 155,592 | 154 s |
| 2A | T06,T07,T17 | Haiku Low | 110,114 | 76 s |
| 2B | T08 | Haiku Medium | 137,607 | 160 s |
| 2C | T09-T11 | Sonnet Medium | 153,374 | 346 s |
| 3A | T08,T12 | Haiku Medium | 193,979 | 273 s |
| 3B1 | T19 | Sonnet Medium | 92,531 | 43 s |
| 3C1 | T15 | Haiku Medium | 141,691 | 157 s |
| 3B2 | T13 | Sonnet Medium | 117,335 | 151 s |
| 3C2 | T14 | Haiku Medium | 169,351 | 169 s |

Sprint 3 result: 6/6 accepted, CI green (Domain 48, Application 19, Persistence 5 = 72 tests). Unplanned launches: 2 (3B split waiting on D17; T15 run early). 
