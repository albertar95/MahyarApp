using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Mahyar.Api.Endpoints;
using Mahyar.Infrastructure.Identity;
using Mahyar.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Mahyar.Api.Tests.E2E
{
    /// <summary>
    /// One database per test run: creates its own SQL Server database, builds both schemas, imports a 2-surah fixture
    /// as a content administrator, and drops the database at the end. Does nothing when ConnectionStrings__Mahyar is not set.
    /// </summary>
    public sealed class E2EFixture : IAsyncLifetime
    {
        public const string AdminRole = "ContentAdministrator";

        public static readonly JsonSerializerOptions Json = CreateJsonOptions();

        private MahyarApiFactory? _factory;
        private string? _connectionString;

        /// <summary>HTTP status of the admin's import of the fixture (done once, when the fixture starts).</summary>
        public HttpStatusCode ImportStatus { get; private set; }

        public HttpClient CreateClient() =>
            (_factory ?? throw new InvalidOperationException("The end-to-end fixture is not running.")).CreateClient();

        /// <summary>A service scope of the running API host (the caller disposes it).</summary>
        public IServiceScope CreateScope() =>
            (_factory ?? throw new InvalidOperationException("The end-to-end fixture is not running.")).Services.CreateScope();

        /// <summary>Runs one SQL statement on the test database, for example to move a time into the past.</summary>
        public async Task ExecuteSqlAsync(string sql)
        {
            using var scope = CreateScope();
            var context = scope.ServiceProvider.GetRequiredService<MahyarDbContext>();
            await context.Database.ExecuteSqlRawAsync(sql);
        }

        /// <summary>
        /// Starts a second API host on the fixture's database with extra settings (the caller disposes it).
        /// Used by tests that need their own configuration, such as a low rate limit.
        /// </summary>
        public MahyarApiFactory CreateFactory(IReadOnlyDictionary<string, string> settings) =>
            new MahyarApiFactory(
                _connectionString ?? throw new InvalidOperationException("The end-to-end fixture is not running."),
                settings);

        public async Task InitializeAsync()
        {
            var baseConnectionString = Environment.GetEnvironmentVariable(SqlServerFactAttribute.ConnectionStringVariable);
            if (string.IsNullOrWhiteSpace(baseConnectionString))
            {
                return; // tests are skipped by SqlServerFactAttribute
            }

            var builder = new SqlConnectionStringBuilder(baseConnectionString)
            {
                InitialCatalog = "MahyarE2E_" + Guid.NewGuid().ToString("N"),
            };

            _connectionString = builder.ConnectionString;
            _factory = new MahyarApiFactory(_connectionString);

            await CreateSchemasAsync();

            var admin = await RegisterAndLoginAsync();
            await MakeContentAdministratorAsync(admin.Email);
            var adminToken = await LoginAsync(admin.Email, admin.Password);

            using var client = CreateClient();
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", adminToken);
            var response = await client.PostAsJsonAsync("/api/v1/content/quran/import", ImportBody(), Json);
            ImportStatus = response.StatusCode;
        }

        public async Task DisposeAsync()
        {
            if (_factory is null)
            {
                return;
            }

            try
            {
                using var scope = _factory.Services.CreateScope();
                var context = scope.ServiceProvider.GetRequiredService<MahyarDbContext>();
                await context.Database.EnsureDeletedAsync();
            }
            finally
            {
                await _factory.DisposeAsync();
            }
        }

        /// <summary>Registers a new user with a unique email and a random password, and logs in.</summary>
        public async Task<TestUser> RegisterAndLoginAsync()
        {
            var email = $"user-{Guid.NewGuid():N}@example.test";
            var password = "Pw-" + Guid.NewGuid().ToString("N");

            using var client = CreateClient();
            var register = await client.PostAsJsonAsync(
                "/api/v1/identity/register",
                new RegisterUserRequest(email, password, "E2E User", "en", "UTC"),
                Json);
            Assert.Equal(HttpStatusCode.Created, register.StatusCode);
            var body = await register.Content.ReadFromJsonAsync<RegisterUserResponse>(Json);
            Assert.NotNull(body);

            var token = await LoginAsync(email, password);

            return new TestUser(body.UserId, email, password, token);
        }

        public async Task<string> LoginAsync(string email, string password)
        {
            using var client = CreateClient();
            var response = await client.PostAsJsonAsync("/api/v1/identity/login", new LoginRequest(email, password), Json);
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            var body = await response.Content.ReadFromJsonAsync<LoginResponse>(Json);
            Assert.NotNull(body);

            return body.AccessToken;
        }

        /// <summary>Gives the user the ContentAdministrator role with the app's own RoleManager and UserManager (the user must log in again).</summary>
        public async Task MakeContentAdministratorAsync(string email)
        {
            using var scope = (_factory ?? throw new InvalidOperationException("The end-to-end fixture is not running.")).Services.CreateScope();
            var roles = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole<Guid>>>();
            var users = scope.ServiceProvider.GetRequiredService<UserManager<MahyarAccount>>();

            if (!await roles.RoleExistsAsync(AdminRole))
            {
                var created = await roles.CreateAsync(new IdentityRole<Guid>(AdminRole));
                Assert.True(created.Succeeded);
            }

            var account = await users.FindByEmailAsync(email);
            Assert.NotNull(account);
            var added = await users.AddToRoleAsync(account, AdminRole);
            Assert.True(added.Succeeded);
        }

        public static HttpClient WithToken(HttpClient client, string token)
        {
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
            return client;
        }

        /// <summary>A two-surah import body: surah 1 with 7 verses and surah 2 with 3 verses.</summary>
        public static object ImportBody() => new
        {
            source = "e2e-fixture",
            version = "v1",
            surahs = new[]
            {
                ImportSurah(1, "Al-Fatiha", "The Opening", 7),
                ImportSurah(2, "Al-Baqarah", "The Cow", 3),
            },
        };

        private static object ImportSurah(int number, string transliteratedName, string meaning, int verseCount) => new
        {
            number,
            arabicName = "surah " + number,
            transliteratedName,
            englishMeaning = meaning,
            revelationType = "Meccan",
            orderOfRevelation = number,
            verses = Enumerable.Range(1, verseCount)
                .Select(verse => new { verseNumber = verse, arabicText = $"text {number}:{verse}", juz = 1, hizb = 1, page = 1, ruku = 1 })
                .ToArray(),
        };

        private async Task CreateSchemasAsync()
        {
            using var scope = _factory!.Services.CreateScope();

            // Apply the real migrations, so that they are proven on SQL Server.
            var mainContext = scope.ServiceProvider.GetRequiredService<MahyarDbContext>();
            await mainContext.Database.MigrateAsync();

            var identityContext = scope.ServiceProvider.GetRequiredService<MahyarIdentityDbContext>();
            await identityContext.Database.MigrateAsync();
        }

        private static JsonSerializerOptions CreateJsonOptions()
        {
            var options = new JsonSerializerOptions(JsonSerializerDefaults.Web);
            options.Converters.Add(new JsonStringEnumConverter());
            return options;
        }
    }

    public sealed record TestUser(Guid UserId, string Email, string Password, string Token);

    [CollectionDefinition(Name)]
    public sealed class E2ECollection : ICollectionFixture<E2EFixture>
    {
        public const string Name = "E2E";
    }
}
