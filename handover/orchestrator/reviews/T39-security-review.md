# T39 Security review: identity, tokens, admin, reading access

Scope: Infrastructure/Mahyar.Infrastructure, Api/Mahyar.Api (Program.cs, CurrentUser.cs, Endpoints, ErrorHandling, appsettings.json), Applications/Mahyar.Application Identity and Reading handlers, ADR-002, ADR-003.
Method: read-only reading of the code. The application was not run and no external service was contacted. Nothing was compiled or executed.
Planned items (F29, OD3, sprint 7: refresh tokens, lockout end-to-end, rate limiting, breached-password list, clean-up of disabled accounts) are marked "planned" and rated Low.
Line numbers refer to the working copy on branch orchestrator/sprint-6 at the time of review.

Independence note: UC-25 ownership depends on Persistence/Mahyar.Persistence/Reading/ReadingProgressQueries.cs, written in task T32b of the same launch by the same agent. It is not in the T39 input list and is listed in part 2 only for completeness. Have it checked by someone else.

## Findings

| ID | Severity | Category | File:line | Evidence (quoted) |
|----|----------|----------|-----------|-------------------|
| S1 | Medium | authn / lockout | Infrastructure/Mahyar.Infrastructure/Identity/AuthenticationGateway.cs:46 | `await _userManager.AccessFailedAsync(account);` |
| S2 | Medium | user enumeration (timing) | Infrastructure/Mahyar.Infrastructure/Identity/AuthenticationGateway.cs:29 | `if (account is null)` |
| S3 | Medium | UC-01 compensation | Applications/Mahyar.Application/Identity/Uc01RegisterUser/Uc01RegisterUserHandler.cs:59 | `await _accounts.DeleteAccountAsync(userId, CancellationToken.None);` |
| S4 | Medium | account takeover / squatting | Applications/Mahyar.Application/Identity/Uc01RegisterUser/Uc01RegisterUserHandler.cs:52 | `await _accounts.EnableAccountAsync(userId, cancellationToken);` |
| S5 | Medium | transport security | Api/Mahyar.Api/Program.cs:118 | `app.UseExceptionHandler();` |
| S6 | Low | user enumeration (response) | Applications/Mahyar.Application/Identity/Uc01RegisterUser/Uc01RegisterUserHandler.cs:34 | `throw new ConflictException("identity.account_exists", "An account with this email already exists.");` |
| S7 | Low | error handling / logging | Api/Mahyar.Api/ErrorHandling/ProblemDetailsExceptionHandler.cs:36 | `InvalidOperationException => (StatusCodes.Status409Conflict, "conflict.invalid_operation"),` |
| S8 | Low | security logging | Api/Mahyar.Api/ErrorHandling/ProblemDetailsExceptionHandler.cs:42 | `if (status == StatusCodes.Status500InternalServerError)` |
| S9 | Low | secrets / config | Infrastructure/Mahyar.Infrastructure/Tokens/JwtOptions.cs:34 | `if (SigningKey is null \|\| Encoding.UTF8.GetByteCount(SigningKey) < MinimumSigningKeyBytes)` |
| S10 | Low | config | Api/Mahyar.Api/appsettings.json:14 | `"Mahyar": "Server=(localdb)\\MSSQLLocalDB;Database=Mahyar;Trusted_Connection=True;TrustServerCertificate=True"` |
| S11 | Low | CORS | Api/Mahyar.Api/Program.cs:120 | `app.UseAuthorization();` |
| S12 | Low | secret leakage (latent) | Applications/Mahyar.Application/Identity/Uc01RegisterUser/Uc01RegisterUserCommand.cs:4 | `public sealed record Uc01RegisterUserCommand(string Email, string Password, string DisplayName, string Language, string TimeZone);` |
| S13 | Low (planned) | token revocation | Api/Mahyar.Api/Program.cs:82 | `options.Events = new JwtBearerEvents` |
| S14 | Low (planned) | rate limiting / lockout abuse | Infrastructure/Mahyar.Infrastructure/Identity/AuthenticationGateway.cs:39 | `if (await _userManager.IsLockedOutAsync(account))` |
| S15 | Low (planned) | password policy | Infrastructure/Mahyar.Infrastructure/DependencyInjection.cs:25 | `options.Password.RequiredUniqueChars = 1;` |
| S16 | Low (planned) | orphan accounts | Applications/Mahyar.Application/Identity/Uc01RegisterUser/Uc01RegisterUserHandler.cs:63 | `// swallowed by design` |

### Details

S1 | Medium | authn / lockout | AuthenticationGateway.cs:46 | `await _userManager.AccessFailedAsync(account);`
- Scenario: the result of AccessFailedAsync is discarded. ASP.NET Core Identity counts failures by read, increment, update, guarded by the account's ConcurrencyStamp, and reports a lost update as a failed IdentityResult, not as an exception. An attacker who sends many password guesses for one email in parallel makes most of the updates lose the race, so the counter rises far slower than the number of guesses and the limit of 5 (DependencyInjection.cs:27) is exceeded. This is behaviour of the framework that this material cannot show, so confirm it with a test (parallel wrong passwords, then check AccessFailedCount).
- Fix: check the IdentityResult and retry the increment on a concurrency failure, or serialise attempts per account; add login rate limiting (sprint 7).

S2 | Medium | user enumeration (timing) | AuthenticationGateway.cs:29 | `if (account is null)`
- Scenario: an unknown email returns at line 31 after one lookup with no password hashing. A known, enabled account runs the password hasher (line 44). The disabled (line 34) and locked-out (line 39) paths also return without hashing. The response body is the same generic failure (F30), but an attacker measuring response time can tell registered emails from unregistered ones, and can tell locked or disabled accounts. A malformed email also returns early (Uc04LoginHandler.cs:39).
- Fix: when the account is missing, disabled or locked, run one dummy hash verification (for example IPasswordHasher.VerifyHashedPassword against a fixed hash) before returning, so all paths cost about the same.

S3 | Medium | UC-01 compensation | Uc01RegisterUserHandler.cs:59 | `await _accounts.DeleteAccountAsync(userId, CancellationToken.None);`
- Scenario: the Domain User is saved at line 49, then EnableAccountAsync (line 52) fails, for example a database error. The catch block deletes only the identity account. The saved User row stays. Every later registration with that email now hits `_users.ExistsByEmailAsync` (line 33) and gets 409 identity.account_exists, and nobody can log in with it (no identity account). The email is blocked permanently. ADR-002 point 3 step f lists only the account deletion, so the ADR has the same gap.
- Fix: in compensation also remove the saved User (add a Remove to IUserRepository, or a compensating delete), or enable the account before the User is committed, or add a clean-up that deletes Users that have no identity account.

S4 | Medium | account takeover / email squatting | Uc01RegisterUserHandler.cs:52 | `await _accounts.EnableAccountAsync(userId, cancellationToken);`
- Scenario: the account is enabled immediately after save, with no proof that the caller owns the email (no confirmation mail). An attacker registers victim@example.com with the attacker's own password. The real owner then gets 409 when registering, and any future password-reset or email-based feature would deliver control of that account to whoever registered first. ADR-002 lists email confirmation as an open question, so this is a known gap but not yet decided.
- Fix: require email confirmation before IsEnabled is set (or before the first login), or decide and document that the risk is accepted until the Notification context exists.

S5 | Medium | transport security | Program.cs:118 | `app.UseExceptionHandler();`
- Scenario: Program.cs has no UseHttpsRedirection, no UseHsts and no forwarded-headers setup, and the API project has no Properties/launchSettings.json. A search of Api, Infrastructure, Applications and Persistence for HttpsRedirection, UseHsts, ForwardedHeaders returned nothing. Passwords (POST /identity/login, /identity/register) and bearer tokens are accepted over plain HTTP; MIGRATIONS.md step 7 uses http://localhost:5000. A client or proxy that talks HTTP on an untrusted network exposes both. Hosting is undecided (F12), so TLS may be terminated by a proxy, but nothing in the code enforces it.
- Fix: add `app.UseHttpsRedirection();` and, outside Development, `app.UseHsts();`; if a reverse proxy terminates TLS, add UseForwardedHeaders with known proxies.

S6 | Low | user enumeration (response) | Uc01RegisterUserHandler.cs:34 | `throw new ConflictException("identity.account_exists", "An account with this email already exists.");`
- Scenario: POST /api/v1/identity/register with a known email returns 409 and a new email returns 201, so anyone can test whether an email has an account, with no login. A race with an identity-level duplicate returns the same code (line 77). It is a use-case rule (UC-01 rejects an existing account) and an open question in ADR-002 point 8, and it also gives a faster response than a new registration (no hashing).
- Fix: keep for now; decide with the owner whether to answer 201 either way and tell the owner by email; add rate limiting (sprint 7).

S7 | Low | error handling | ProblemDetailsExceptionHandler.cs:36 | `InvalidOperationException => (StatusCodes.Status409Conflict, "conflict.invalid_operation"),`
- Scenario: every InvalidOperationException is answered as a client conflict and is not logged (only 500 is logged, line 42). Infrastructure faults throw this type, for example AccountGateway.cs:66 `throw new InvalidOperationException("The identity account could not be enabled.");` and line 73 for delete. A failing identity store during registration therefore looks like "409 conflict" to the client and leaves no log entry. No exception text reaches the response (confirmed), so there is no leak, but real faults are hidden.
- Fix: use a dedicated exception type for infrastructure failures (map to 503/500 and log), and log any exception that is mapped from a framework exception type.

S8 | Low | security logging | ProblemDetailsExceptionHandler.cs:42 | `if (status == StatusCodes.Status500InternalServerError)`
- Scenario: nothing is logged for 401 login failures, lockouts or 403 admin denials (no ILogger use in the Application, Infrastructure or Identity code; the only logger is in this handler). A password-guessing run against one account, or repeated 403 on /content/quran/import, leaves no trace. ADR-002 point 9 asks that logs carry UserId, not email.
- Fix: log login failure and lockout events (event id, UserId when known, no email, no password) and 403 on the content group.

S9 | Low | secrets / config | JwtOptions.cs:34 | `if (SigningKey is null || Encoding.UTF8.GetByteCount(SigningKey) < MinimumSigningKeyBytes)`
- Scenario: only the byte length (32) is checked, so a key such as 32 repeated characters or a dictionary phrase passes, and anyone holding one captured token can brute-force it offline and mint tokens with any role. AccessTokenLifetime (line 39, `if (AccessTokenLifetime <= TimeSpan.Zero)`) has no upper bound, so a config value of days passes. The key itself is not in appsettings.json and the error message never contains it (confirmed, see NO FINDING).
- Fix: require a key generated as 32 random bytes (for example Base64 of at least 32 bytes) and cap the lifetime (for example 1 hour) in Validate().

S10 | Low | config | appsettings.json:14 | `"Mahyar": "Server=(localdb)\\MSSQLLocalDB;Database=Mahyar;Trusted_Connection=True;TrustServerCertificate=True"`
- Scenario: this is the base appsettings.json, and there is no appsettings.Development.json or appsettings.Production.json, so TrustServerCertificate=True applies to every environment unless an environment override replaces the whole string. In a deployment that forgets the override, the database connection does not validate the server certificate and can be intercepted. It points to LocalDB, so it fails safe in production (no LocalDB there), but the setting is likely to be copied.
- Fix: move the LocalDB string to appsettings.Development.json and keep the base file without a connection string.

S11 | Low | CORS | Program.cs:120 | `app.UseAuthorization();`
- Scenario: ADR-003 point 8 requires CORS with an explicit origin list; Program.cs has no AddCors or UseCors (search returned nothing). No origin is allowed, so browsers block cross-origin calls (fail-closed, no exposure today), but the planned web client will fail until it is added, and a developer may then add AllowAnyOrigin to fix it.
- Fix: add a named CORS policy that reads the allowed origins from configuration, and never use AllowAnyOrigin together with credentials.

S12 | Low | secret leakage (latent) | Uc01RegisterUserCommand.cs:4 | `public sealed record Uc01RegisterUserCommand(string Email, string Password, string DisplayName, string Language, string TimeZone);`
- Scenario: a C# record generates a ToString that prints every member, including Password. The same applies to Uc04LoginCommand.cs:9 (`public sealed record Uc04LoginCommand(string Email, string Password);`), RegisterUserRequest (IdentityEndpoints.cs:72), LoginRequest (IdentityEndpoints.cs:83), and the token holders Uc04LoginResult.cs:6 and LoginResponse (IdentityEndpoints.cs:86). Nothing logs them today (confirmed by search), but the first `_logger.LogInformation("{Command}", command)` or exception dump would write plaintext passwords or tokens to the logs, against the comment at AccountGateway.cs:12.
- Fix: override PrintMembers/ToString on these records to redact Password and AccessToken, and add a test that ToString does not contain the secret.

S13 | Low (planned) | token revocation | Program.cs:82 | `options.Events = new JwtBearerEvents`
- Scenario: only OnChallenge and OnForbidden are set; there is no OnTokenValidated check of the account. A disabled, locked or deleted account, or an account that lost ContentAdministrator, keeps working until its token expires (15 minutes, JwtOptions.cs:19). ADR-002 lists this window as an open question; refresh tokens and revocation are planned for sprint 7.
- Fix: accepted until sprint 7; then add a revoke list or a security-stamp check.

S14 | Low (planned) | rate limiting / lockout abuse | AuthenticationGateway.cs:39 | `if (await _userManager.IsLockedOutAsync(account))`
- Scenario: there is no rate limiting (Program.cs has no AddRateLimiter). Anyone can lock a known user out for 15 minutes with 5 wrong passwords and repeat it, and can hammer login, register and the anonymous Quran endpoints. Planned for sprint 7 (sprints.md:26).
- Fix: add per-IP and per-account rate limits on /identity/login and /identity/register.

S15 | Low (planned) | password policy | DependencyInjection.cs:25 | `options.Password.RequiredUniqueChars = 1;`
- Scenario: length 10 with no character rules is what ADR-002 point 7 proposes, so a password such as `aaaaaaaaaa` or `1234567890` is accepted until the local breached-password list (OD3, sprint 7) exists.
- Fix: planned breached/common-password check; optionally raise RequiredUniqueChars.

S16 | Low (planned) | orphan accounts | Uc01RegisterUserHandler.cs:63 | `// swallowed by design`
- Scenario: when DeleteAccountAsync fails, the exception is swallowed with no log entry (lines 61 to 64), so the disabled account stays and holds the email (a later registration gets DuplicateEmail, 409) and nobody is told. The clean-up job is planned for sprint 7 (sprints.md:26). Related to S3.
- Fix: log the failure with the UserId (no email) so orphans can be found; build the clean-up job.

## NO FINDING

- Token validation parameters (Program.cs:67-79): issuer, audience, lifetime and signing key are all validated (ValidateIssuer/Audience/Lifetime/IssuerSigningKey = true); ClockSkew is 1 minute as in ADR-002 point 7; unsigned tokens are rejected (RequireSignedTokens is the default); MapInboundClaims = false so `sub` and `role` are read as issued. Hardening only: ValidAlgorithms is not set, so HS384/HS512 tokens signed with the same key would also validate; this needs the key, so it is not a finding.
- Token issuing (JwtAccessTokenIssuer.cs): HMAC-SHA256, claims limited to sub, jti and role plus timing claims, no email or name, same key bytes as validation, lifetime from options (15 minutes by default).
- Secret handling: no SigningKey in appsettings.json (only Issuer, Audience, AccessTokenLifetime); Validate() throws at start-up without the key and its message names the field, never the value (JwtOptions.cs:46); the key is not logged.
- Lockout options (DependencyInjection.cs:27-29): 5 attempts, 15 minutes, AllowedForNewUsers = true as in ADR-002 point 7; locked accounts are rejected before the password check (AuthenticationGateway.cs:39). End-to-end test and rate limiting are planned (see S1, S14).
- Password options: RequiredLength = 10 and no character-class rules match ADR-002 point 7; default Identity hasher is used.
- Login response (F30): every failure (unknown email, malformed email, not enabled, locked out, wrong password, no Domain User) ends in the same exception, code identity.invalid_credentials and message (Uc04LoginHandler.cs:39, 45, 50). The body does not differ. Only timing differs (S2).
- Error responses: ProblemDetailsExceptionHandler never writes the exception message or `detail`; only status, title, instance, code and traceId (lines 61-68); JwtBearer 401/403 use the same writer without token or exception text (Program.cs:84-92); 500 is generic. Domain ArgumentException text (which includes input values) is not copied to the client.
- Authorization defaults: FallbackPolicy requires an authenticated user (Program.cs:99-101); middleware order UseAuthentication then UseAuthorization is correct (lines 119-120). Anonymous endpoints are explicit: register and login (IdentityEndpoints.cs:20, 28) and the Quran GET group (QuranEndpoints.cs:23). The reading group has no explicit RequireAuthorization and relies on the fallback policy (ReadingEndpoints.cs:24); this works today, and adding `.RequireAuthorization()` would make it independent of the fallback.
- Roles: no endpoint lets a caller choose or change a role; the registration request has no role field (IdentityEndpoints.cs:72-77); roles are read from the identity store at login only (AuthenticationGateway.cs:55); the implicit role "User" is added by code, not stored.
- Swagger and Swagger UI are mapped only in Development (Program.cs:112-116).
- Caller identity: the endpoints take the user id from the `sub` claim through CurrentUser.GetUserId (ReadingEndpoints.cs:61, 84, 105, 121, 138); no request body or route carries a user id; a missing or non-Guid `sub` gives 401 (CurrentUser.cs:14-18).
- Account creation: the account is created with IsEnabled = false (AccountGateway.cs:36) and enabled only after the User is saved; failure messages in AccountGateway do not contain the password (lines 66, 73, 88).
- UC-01 concurrency: two parallel registrations with one email are stopped by Identity's DuplicateUserName/DuplicateEmail and mapped to 409 (AccountGateway.cs:104-107) and by the unique indexes (MahyarIdentityDbContext.cs:21, ADR-001).

## Part 1: broad review

Covered by the Findings and NO FINDING sections above, in this order: token validation parameters (NO FINDING, S9, S13), secret handling (NO FINDING, S9, S10, S12), password and lockout options (S1, S14, S15, NO FINDING), user enumeration in UC-01 and UC-04 (S2, S6), compensation path in UC-01 (S3, S4, S16), error responses (S7, S8, NO FINDING), authorization defaults and admin role checks (NO FINDING, part 3), CORS and HTTPS (S5, S11, S10).

## Part 2: ownership of reading plans and sessions

Rule: a user may read or change only their own reading plans and sessions.

| Endpoint | Id taken from | Where ownership is checked | What another user's id returns |
|----------|---------------|----------------------------|--------------------------------|
| POST /api/v1/reading/plans (UC-21) | none (user id from token, ReadingEndpoints.cs:61) | not needed: the plan is created with the caller's id (Uc21CreateReadingPlanHandler.cs:39) | n/a |
| PUT /api/v1/reading/plans/{planId} (UC-22) | route, ReadingEndpoints.cs:31 | handler, Uc22UpdateReadingPlanHandler.cs:38 `if (plan is null \|\| plan.UserId != caller)`, before any change | 404 reading.plan_not_found, identical to a missing plan |
| POST /api/v1/reading/sessions (UC-23) | optional planId in the body, ReadingEndpoints.cs:105 | handler, Uc23StartReadingSessionHandler.cs:41 `if (plan is null \|\| plan.UserId != userId)`; the session gets the caller's id (line 49) | 404 reading.plan_not_found, identical to a missing plan |
| POST /api/v1/reading/sessions/{sessionId}/complete (UC-24) | route, ReadingEndpoints.cs:39 | handler, Uc24CompleteReadingSessionHandler.cs:41 `if (session is null \|\| session.UserId != userId)`; the linked plan is changed only if `plan.UserId == userId` (line 55) | 404 reading.session_not_found, identical to a missing session |
| GET /api/v1/reading/progress?planId= (UC-25) | query | read model filters every plan and session by the caller (ReadingProgressQueries.cs:27, 31) and returns null when the plan is not the caller's; handler turns null into 404 (Uc25ViewReadingProgressHandler.cs:26) | 404 reading.plan_not_found, identical to a missing plan; without planId only the caller's plans are returned |

Result: no finding. Ownership is checked in every handler before any change, with one message and one code for "missing" and "someone else's", so there is no 403 leak and no way to tell whether another user's id exists. Other observations:
- The repositories do not filter by user (by design in T32b); safety rests on the handler check. Each of the four handlers has it. A new handler that loads by id without the check would expose data, so a test per handler for "another user's id returns 404" is recommended.
- A route id that is not a Guid does not match the route (`:guid`, ReadingEndpoints.cs:31, 39) and a query planId that is not a Guid gives 400; the all-zero Guid gives 400 (from `From`) in every case, for own and foreign alike, so it reveals nothing.
- No other endpoint takes a plan id or session id. The Location header of UC-21 (ReadingEndpoints.cs:72) points to a route that does not exist yet; it carries only the caller's own plan id.
- The read model in part 2 is T32b code (see the independence note).

## Part 3: endpoints that change Quran content

The routes of Program.cs:121-124 and all `Map*` calls in Api/Mahyar.Api/Endpoints were listed. The only endpoint that changes Quran content is:

| Endpoint | Authorization | Evidence |
|----------|---------------|----------|
| POST /api/v1/content/quran/import (UC-48) | whole group requires the ContentAdministrator policy, which is `RequireRole("ContentAdministrator")` | ContentEndpoints.cs:20 `.RequireAuthorization("ContentAdministrator");`, Program.cs:102 `options.AddPolicy("ContentAdministrator", policy => policy.RequireRole("ContentAdministrator"));` |

Other groups: Quran (QuranEndpoints.cs:26, 32, 39) has only GET endpoints and is anonymous by decision D21; Identity has register and login only; Reading changes only reading data. Result: no finding. The role comes from the `role` claim (RoleClaimType = "role", Program.cs:78) and is compared case-sensitively with the name used in the SQL of MIGRATIONS.md. No endpoint grants the role. A removed role stays valid until the token expires (S13). UC-49 to UC-53 have no endpoints yet; they must be added inside the same ContentEndpoints group.
