using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Mahyar.Api.Endpoints;

namespace Mahyar.Api.Tests.E2E
{
    /// <summary>
    /// End-to-end checks of the user profile and preferences endpoints (UC-02, UC-03) against the real API and a real
    /// SQL Server (skipped without ConnectionStrings__Mahyar). Every test registers its own user with a unique email.
    /// </summary>
    [Collection(E2ECollection.Name)]
    public class UserEndToEndTests
    {
        private const string ProfilePath = "/api/v1/users/me/profile";
        private const string PreferencesPath = "/api/v1/users/me/preferences";

        private readonly E2EFixture _fixture;

        public UserEndToEndTests(E2EFixture fixture)
        {
            _fixture = fixture;
        }

        [SqlServerFact]
        public async Task PutProfile_with_a_valid_token_returns_200_and_the_new_display_name()
        {
            var user = await _fixture.RegisterAndLoginAsync();
            using var client = E2EFixture.WithToken(_fixture.CreateClient(), user.Token);

            var response = await client.PutAsJsonAsync(
                ProfilePath,
                new { displayName = "Sara", bio = "Hello", avatarUrl = (string?)null },
                E2EFixture.Json);

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
            Assert.Equal("Sara", document.RootElement.GetProperty("displayName").GetString());
        }

        [SqlServerFact]
        public async Task PutPreferences_with_theme_dark_returns_200_and_the_theme_Dark()
        {
            var user = await _fixture.RegisterAndLoginAsync();
            using var client = E2EFixture.WithToken(_fixture.CreateClient(), user.Token);

            var response = await client.PutAsJsonAsync(
                PreferencesPath,
                new { language = "fa", theme = "dark", notificationsEnabled = true },
                E2EFixture.Json);

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
            Assert.Equal("Dark", document.RootElement.GetProperty("theme").GetString());
        }

        [SqlServerFact]
        public async Task PutPreferences_with_an_unknown_theme_returns_400_with_code_identity_invalid_theme()
        {
            var user = await _fixture.RegisterAndLoginAsync();
            using var client = E2EFixture.WithToken(_fixture.CreateClient(), user.Token);

            var response = await client.PutAsJsonAsync(
                PreferencesPath,
                new { language = "fa", theme = "blue", notificationsEnabled = true },
                E2EFixture.Json);

            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
            Assert.Equal("identity.invalid_theme", await ReadCodeAsync(response));
        }

        [SqlServerFact]
        public async Task PutProfile_without_a_token_returns_401()
        {
            using var anonymous = _fixture.CreateClient();

            var response = await anonymous.PutAsJsonAsync(
                ProfilePath,
                new { displayName = "Sara", bio = (string?)null, avatarUrl = (string?)null },
                E2EFixture.Json);

            Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        }

        private static async Task<string?> ReadCodeAsync(HttpResponseMessage response)
        {
            var text = await response.Content.ReadAsStringAsync();
            using var document = JsonDocument.Parse(text);
            return document.RootElement.TryGetProperty("code", out var code) ? code.GetString() : null;
        }
    }
}
