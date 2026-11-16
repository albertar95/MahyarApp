using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Mahyar.Api.Endpoints;

namespace Mahyar.Api.Tests.E2E
{
    /// <summary>
    /// End-to-end checks of refresh tokens, logout, lockout and rate limiting against the real API and a real SQL Server
    /// (skipped without ConnectionStrings__Mahyar). Every test registers its own users with unique emails.
    /// </summary>
    [Collection(E2ECollection.Name)]
    public class TokenEndToEndTests
    {
        private const string LoginPath = "/api/v1/identity/login";
        private const string RefreshPath = "/api/v1/identity/refresh";
        private const string LogoutPath = "/api/v1/identity/logout";
        private const string ProgressPath = "/api/v1/reading/progress";

        private readonly E2EFixture _fixture;

        public TokenEndToEndTests(E2EFixture fixture)
        {
            _fixture = fixture;
        }

        [SqlServerFact]
        public async Task Login_returns_an_access_token_and_a_refresh_token()
        {
            var user = await RegisterAsync();

            var login = await LoginFullAsync(user.Email, user.Password);

            Assert.False(string.IsNullOrWhiteSpace(login.AccessToken));
            Assert.False(string.IsNullOrWhiteSpace(login.RefreshToken));
            Assert.True(login.RefreshTokenExpiresAtUtc > DateTime.UtcNow);
        }

        [SqlServerFact]
        public async Task Refresh_returns_a_new_token_pair_and_the_old_refresh_token_stops_working()
        {
            var user = await RegisterAsync();
            var login = await LoginFullAsync(user.Email, user.Password);

            var refreshed = await RefreshAsync(login.RefreshToken);
            Assert.Equal(HttpStatusCode.OK, refreshed.StatusCode);
            var pair = await refreshed.Content.ReadFromJsonAsync<RefreshResponse>(E2EFixture.Json);
            Assert.NotNull(pair);
            Assert.False(string.IsNullOrWhiteSpace(pair.AccessToken));
            Assert.False(string.IsNullOrWhiteSpace(pair.RefreshToken));
            Assert.NotEqual(login.RefreshToken, pair.RefreshToken);

            var reused = await RefreshAsync(login.RefreshToken);
            Assert.Equal(HttpStatusCode.Unauthorized, reused.StatusCode);
            Assert.Equal("identity.invalid_refresh_token", await ReadCodeAsync(reused));
        }

        [SqlServerFact]
        public async Task Reusing_a_rotated_refresh_token_returns_401_and_revokes_the_family()
        {
            var user = await RegisterAsync();
            var login = await LoginFullAsync(user.Email, user.Password);

            var refreshed = await RefreshAsync(login.RefreshToken);
            Assert.Equal(HttpStatusCode.OK, refreshed.StatusCode);
            var pair = await refreshed.Content.ReadFromJsonAsync<RefreshResponse>(E2EFixture.Json);
            Assert.NotNull(pair);

            // reuse of the already rotated token is detected ...
            var reused = await RefreshAsync(login.RefreshToken);
            Assert.Equal(HttpStatusCode.Unauthorized, reused.StatusCode);

            // ... and the token that was issued by the rotation is revoked too
            var successor = await RefreshAsync(pair.RefreshToken);
            Assert.Equal(HttpStatusCode.Unauthorized, successor.StatusCode);
            Assert.Equal("identity.invalid_refresh_token", await ReadCodeAsync(successor));
        }

        [SqlServerFact]
        public async Task A_refreshed_access_token_works_on_a_protected_endpoint()
        {
            var user = await RegisterAsync();
            var login = await LoginFullAsync(user.Email, user.Password);

            var refreshed = await RefreshAsync(login.RefreshToken);
            Assert.Equal(HttpStatusCode.OK, refreshed.StatusCode);
            var pair = await refreshed.Content.ReadFromJsonAsync<RefreshResponse>(E2EFixture.Json);
            Assert.NotNull(pair);

            using var client = E2EFixture.WithToken(_fixture.CreateClient(), pair.AccessToken);
            var progress = await client.GetAsync(ProgressPath);

            Assert.Equal(HttpStatusCode.OK, progress.StatusCode);
        }

        [SqlServerFact]
        public async Task Logout_returns_204_and_the_refresh_token_from_before_it_stops_working()
        {
            var user = await RegisterAsync();
            var login = await LoginFullAsync(user.Email, user.Password);

            using var client = E2EFixture.WithToken(_fixture.CreateClient(), login.AccessToken);
            var logout = await client.PostAsync(LogoutPath, content: null);
            Assert.Equal(HttpStatusCode.NoContent, logout.StatusCode);

            var refreshed = await RefreshAsync(login.RefreshToken);
            Assert.Equal(HttpStatusCode.Unauthorized, refreshed.StatusCode);
            Assert.Equal("identity.invalid_refresh_token", await ReadCodeAsync(refreshed));
        }

        [SqlServerFact]
        public async Task Logout_without_a_token_returns_401()
        {
            using var anonymous = _fixture.CreateClient();

            var logout = await anonymous.PostAsync(LogoutPath, content: null);

            Assert.Equal(HttpStatusCode.Unauthorized, logout.StatusCode);
        }

        [SqlServerFact]
        public async Task Five_wrong_passwords_lock_the_account_so_the_correct_password_returns_401()
        {
            var user = await RegisterAsync();

            using var client = _fixture.CreateClient();
            for (var attempt = 0; attempt < 5; attempt++)
            {
                var wrong = await client.PostAsJsonAsync(
                    LoginPath,
                    new LoginRequest(user.Email, "Wrong-" + Guid.NewGuid().ToString("N")),
                    E2EFixture.Json);
                Assert.Equal(HttpStatusCode.Unauthorized, wrong.StatusCode);
            }

            var locked = await client.PostAsJsonAsync(LoginPath, new LoginRequest(user.Email, user.Password), E2EFixture.Json);

            Assert.Equal(HttpStatusCode.Unauthorized, locked.StatusCode);
            Assert.Equal("identity.invalid_credentials", await ReadCodeAsync(locked));
        }

        [SqlServerFact]
        public async Task The_fourth_login_within_the_window_returns_429_when_the_limit_is_three()
        {
            var settings = new Dictionary<string, string>
            {
                ["RateLimiting:Identity:PermitLimit"] = "3",
                ["RateLimiting:Identity:WindowSeconds"] = "60",
            };
            await using var factory = _fixture.CreateFactory(settings);
            using var client = factory.CreateClient();
            var request = new LoginRequest($"nobody-{Guid.NewGuid():N}@example.test", "Pw-" + Guid.NewGuid().ToString("N"));

            for (var attempt = 0; attempt < 3; attempt++)
            {
                var allowed = await client.PostAsJsonAsync(LoginPath, request, E2EFixture.Json);
                Assert.NotEqual(HttpStatusCode.TooManyRequests, allowed.StatusCode);
            }

            var limited = await client.PostAsJsonAsync(LoginPath, request, E2EFixture.Json);

            Assert.Equal(HttpStatusCode.TooManyRequests, limited.StatusCode);
            Assert.Equal("identity.too_many_requests", await ReadCodeAsync(limited));
        }

        private async Task<TestUser> RegisterAsync()
        {
            var email = $"token-{Guid.NewGuid():N}@example.test";
            var password = "Pw-" + Guid.NewGuid().ToString("N");

            using var client = _fixture.CreateClient();
            var register = await client.PostAsJsonAsync(
                "/api/v1/identity/register",
                new RegisterUserRequest(email, password, "Token User", "en", "UTC"),
                E2EFixture.Json);
            Assert.Equal(HttpStatusCode.Created, register.StatusCode);
            var body = await register.Content.ReadFromJsonAsync<RegisterUserResponse>(E2EFixture.Json);
            Assert.NotNull(body);

            return new TestUser(body.UserId, email, password, string.Empty);
        }

        private async Task<LoginResponse> LoginFullAsync(string email, string password)
        {
            using var client = _fixture.CreateClient();
            var response = await client.PostAsJsonAsync(LoginPath, new LoginRequest(email, password), E2EFixture.Json);
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            var body = await response.Content.ReadFromJsonAsync<LoginResponse>(E2EFixture.Json);
            Assert.NotNull(body);

            return body;
        }

        private async Task<HttpResponseMessage> RefreshAsync(string refreshToken)
        {
            using var client = _fixture.CreateClient();
            return await client.PostAsJsonAsync(RefreshPath, new RefreshRequest(refreshToken), E2EFixture.Json);
        }

        private static async Task<string?> ReadCodeAsync(HttpResponseMessage response)
        {
            var text = await response.Content.ReadAsStringAsync();
            using var document = JsonDocument.Parse(text);
            return document.RootElement.TryGetProperty("code", out var code) ? code.GetString() : null;
        }
    }
}
