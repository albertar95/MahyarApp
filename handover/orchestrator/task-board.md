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

| T32a | EF ctors ReadingPlan/ReadingSession | 6 | Haiku Low->Medium (shared launch) / Haiku Medium | Accepted (CI) | |
| T32c | EF ctors ReadingGoal/ReadingProgress/ReadingRange | 6 | Haiku Low->Medium / Haiku Medium | Accepted (CI) | |
| T38 | Architecture tests (csproj rules, ADR-004) | 6 | Haiku Medium / Haiku Medium | Accepted (CI) | in Mahyar.Application.Tests/Architecture |
| T32b | Reading persistence + DI | 6 | Sonnet Medium / Sonnet Medium | Accepted (CI) + minor fix D36 | Development start-up fixed |
| T39 | Security review | 6 | Sonnet Medium / Sonnet Medium | Accepted | 16 findings, 5 Medium (4 Verified) -> sprint 7 |
| T34 | Reading persistence tests + UTC converter | 6 | Haiku Medium / Haiku Medium | Accepted (CI) | 14 tests |
| T35 | API E2E on SQL Server + app-start test | 6 | Sonnet Medium / Sonnet Medium | Accepted (CI) | 6 tests, ran on SQL Server service |
| T37 | Initial migrations | 6 | - | Owner (D32) | owner runs dotnet ef locally |

| T40 | Refresh/logout Application handlers, login returns refresh | 7a | Sonnet Medium / Sonnet Medium | Accepted (CI) | |
| T42 | RefreshTokenService + auth.RefreshTokens | 7a | Sonnet Medium / Sonnet Medium | Accepted (CI) | 1 question answered from source (D43) |
| T44 | Refresh/logout endpoints, rate limiting, HTTPS/HSTS | 7a | Sonnet Medium / Sonnet Medium | Accepted (CI) | |
| T41 | Application token tests + Uc04 test update | 7a | Haiku Medium / Haiku Medium | Accepted (CI) | return lacked QUESTIONS key (D45) |
| T43 | RefreshTokenService tests (InMemory) | 7a | Haiku Medium / Haiku Medium | Accepted (CI) | concurrency case untested |
| T45 | Token/lockout/429 E2E | 7a | Sonnet Medium / Sonnet Medium | Accepted (CI) | 8 E2E tests |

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
| 6B | T32a,T32c,T38 | Haiku Medium | 131,034 | 108 s |
| 6C | T32b,T39 | Sonnet Medium | 220,345 | 434 s |
| 6D | T34 | Haiku Medium | 133,521 | 111 s |
| 6E | T35 | Sonnet Medium | 133,192 | 155 s |

Sprint 6 result: 7/7 accepted, CI green on 9b92e42 (Domain 81, Application 85, Persistence 28, Infrastructure 10, Api 6 incl. E2E on SQL Server = 210 tests). Launches: 4 (1 over plan, D30). No stray scheduled tasks this session.
| 7A | T40,T42,T44 | Sonnet Medium | 152,982 | 275 s |
| 7B | T41,T43 | Haiku Medium | 169,648 | 218 s |
| 7C | T45 | Sonnet Medium | 100,001 | 52 s |

Sprint 7a result: 6/6 accepted, CI green on 74b2b18 (Domain 94, Application 85, Persistence 28, Infrastructure 20, Api 14 = 241 tests). 3 launches as planned. No stray scheduled tasks.
| 7b-L1 | T46,T47,T48,T49 | Haiku Medium | 154,456 | 136 s |
| 7b-L2 | T51,T50 (+2 revisions: D48, D49) | Sonnet Medium | 342,151 (3 runs) | 428 s |

Sprint 7b result: 6/6 accepted (T46-T51), CI green on 29e59ec (272 tests). T50 and T51 each needed one revision caused by the brief (D48, D49), not counted as attempts. First-try passes: Haiku Medium 4/4, Sonnet Medium 0/2 (brief defects).

## Sprint 7c plan (proposed, needs approval)
| Task | Level | Policy |
| T52 MahyarAccount.CreatedAtUtc, AccountGateway sets it, IAccountGateway lists stale disabled accounts | Sonnet Medium | Ask-first |
| T53 IUserRepository.Remove, UserRepository, UC-01 compensation removes the saved User (S3) | Sonnet Medium | Ask-first |
| T54 Application service OrphanAccountCleanup (disabled > 24 h: remove User if any, then account) | Sonnet Medium | Ask-first |
| T55 Hosted service (hourly) + Program.cs registration + options in appsettings | Haiku Medium | Flag-and-continue |
| T56 tests (Application + Infrastructure) for T52-T54 | Haiku Medium | Flag-and-continue |
| 7c-L1 | T52,T53,T54 | Sonnet Medium | 103,786 | 60 s |
| 7c-L2 | T55,T56,T57,T58 | Haiku Medium | 170,136 | 224 s |

Sprint 7c result: 7/7 accepted first try (T52-T58), CI green on 09fb4c0 (293 tests). 1 minor fix (D57). No stray scheduled tasks.
