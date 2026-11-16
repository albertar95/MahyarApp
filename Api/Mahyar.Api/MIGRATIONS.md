# Migrations and local run

The API has two EF Core contexts: `MahyarDbContext` (Persistence, domain tables) and `MahyarIdentityDbContext` (Infrastructure, ASP.NET Core Identity tables). Migrations are not generated in this sprint; run the commands below when the first migrations are wanted.

Run every command from the repository root.

1. Install the EF Core tool (once, global):

   ```
   dotnet tool install --global dotnet-ef --version 8.0.11
   ```

   The version must match the `Microsoft.EntityFrameworkCore.*` packages (8.0.11). Without it, `dotnet ef` is not found.

2. Add the first domain migration (writes to `Persistence/Mahyar.Persistence/Migrations`):

   ```
   dotnet ef migrations add InitialDomain -p Persistence/Mahyar.Persistence -s Api/Mahyar.Api -c MahyarDbContext -o Migrations
   ```

   `-p` is the project that holds the context and the migrations, `-s` is the startup project that supplies the connection string, `-c` picks the context.

3. Add the identity migration (writes to `Infrastructure/Mahyar.Infrastructure/Identity/Migrations`):

   ```
   dotnet ef migrations add InitialIdentity -p Infrastructure/Mahyar.Infrastructure -s Api/Mahyar.Api -c MahyarIdentityDbContext -o Identity/Migrations
   ```

   The identity tables use the `auth` schema and the `auth.__EFMigrationsHistory` table, so they do not mix with the domain history.

4. Apply the domain migrations to the local database:

   ```
   dotnet ef database update -p Persistence/Mahyar.Persistence -s Api/Mahyar.Api -c MahyarDbContext
   ```

   This creates the `identity` schema tables for `User` and `UserProfile`. The connection string is read from `ConnectionStrings:Mahyar` in `appsettings.json` (a local LocalDB database, no credentials).

5. Apply the identity migrations (same database, separate history):

   ```
   dotnet ef database update -p Infrastructure/Mahyar.Infrastructure -s Api/Mahyar.Api -c MahyarIdentityDbContext
   ```

   Run this after step 4 so the account tables exist before the first registration.

6. Start the API (Swagger UI is served in the Development environment only):

   ```
   dotnet run --project Api/Mahyar.Api
   ```

   The first start fails with "Connection string 'Mahyar' is missing." only if the setting was removed from `appsettings.json`.

7. Register a user (UC-01). The endpoint is anonymous in this sprint; the port in `launchSettings.json` or the console output may differ:

   ```
   curl -i -X POST http://localhost:5000/api/v1/identity/register -H "Content-Type: application/json" -d '{"email":"ali@example.com","password":"Str0ngPassword!","displayName":"Ali","language":"fa","timeZone":"Asia/Tehran"}'
   ```

   A new email returns `201 Created` with a `Location` header and body `{"userId":"<guid>"}`. A repeated email returns `409` as `application/problem+json`.

## Development secrets

The JWT signing key is never committed (decision D21). In development it comes from user-secrets; the API refuses to start without it (`InvalidOperationException`: "JWT options are invalid: SigningKey."). Run from the repository root:

```
dotnet user-secrets init --project Api/Mahyar.Api
dotnet user-secrets set "Jwt:SigningKey" "<at least 32 random characters>" --project Api/Mahyar.Api
```

Issuer, audience and token lifetime are in the `Jwt` section of `appsettings.json` (`mahyar-api`, `mahyar-clients`, `00:15:00`).

Log in (UC-04) and read the `accessToken` from the response:

```
curl -i -X POST http://localhost:5000/api/v1/identity/login -H "Content-Type: application/json" -d '{"email":"ali@example.com","password":"Str0ngPassword!"}'
```

A successful login returns `200` with `{"accessToken":"...","expiresAtUtc":"...","tokenType":"Bearer"}`. Wrong credentials return `401` as `application/problem+json`.

Development-only step: giving an account the `ContentAdministrator` role (needed for `POST /api/v1/content/quran/import`). Role management has no use case yet, so insert the rows by hand into the identity tables (schema `auth`). Replace `<user-id>` with the account id (`auth.AspNetUsers.Id`). Do not do this in production.

```sql
IF NOT EXISTS (SELECT 1 FROM auth.AspNetRoles WHERE NormalizedName = 'CONTENTADMINISTRATOR')
    INSERT INTO auth.AspNetRoles (Id, Name, NormalizedName, ConcurrencyStamp)
    VALUES (NEWID(), 'ContentAdministrator', 'CONTENTADMINISTRATOR', NEWID());

INSERT INTO auth.AspNetUserRoles (UserId, RoleId)
SELECT '<user-id>', Id FROM auth.AspNetRoles WHERE NormalizedName = 'CONTENTADMINISTRATOR';
```

Log in again after the insert: the role is read when the token is issued.
