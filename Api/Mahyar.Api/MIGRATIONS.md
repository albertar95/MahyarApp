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
