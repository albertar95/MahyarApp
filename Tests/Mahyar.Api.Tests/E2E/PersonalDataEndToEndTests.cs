using System.IO.Compression;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Mahyar.Api.Endpoints;

namespace Mahyar.Api.Tests.E2E
{
    /// <summary>
    /// UC-55 and UC-56 against the real API and a real SQL Server (skipped without ConnectionStrings__Mahyar),
    /// with the background jobs running every second.
    /// </summary>
    [Collection(E2ECollection.Name)]
    public class PersonalDataEndToEndTests
    {
        private const string Exports = "/api/v1/users/me/exports";
        private const string Deletion = "/api/v1/users/me/deletion";
        private const string Profile = "/api/v1/users/me/profile";

        private static readonly Dictionary<string, string> FastJobs = new()
        {
            ["PersonalData:ExportInterval"] = "00:00:01",
        };

        private readonly E2EFixture _fixture;

        public PersonalDataEndToEndTests(E2EFixture fixture)
        {
            _fixture = fixture;
        }

        [SqlServerFact]
        public async Task Export_is_built_in_the_background_and_only_the_owner_can_download_it()
        {
            await using var factory = _fixture.CreateFactory(FastJobs);
            var user = await _fixture.RegisterAndLoginAsync();
            var other = await _fixture.RegisterAndLoginAsync();
            using var client = E2EFixture.WithToken(factory.CreateClient(), await LoginOnAsync(factory, user));

            var request = await client.PostAsync(Exports, null);
            Assert.Equal(HttpStatusCode.Accepted, request.StatusCode);
            var id = (await ReadAsync(request)).GetProperty("id").GetGuid();

            var second = await client.PostAsync(Exports, null);
            Assert.Equal(HttpStatusCode.Conflict, second.StatusCode);

            await EventuallyAsync(async () =>
            {
                var list = await ReadAsync(await client.GetAsync(Exports));
                return list[0].GetProperty("status").GetString() == "Ready";
            });

            var download = await client.GetAsync($"{Exports}/{id}/download");
            Assert.Equal(HttpStatusCode.OK, download.StatusCode);
            using var archive = new ZipArchive(await download.Content.ReadAsStreamAsync(), ZipArchiveMode.Read);
            Assert.Equal(
                new[] { "identity.json", "manifest.json", "reading.json", "reminders.json", "study.json" },
                archive.Entries.Select(entry => entry.Name).Order());
            using var reader = new StreamReader(archive.GetEntry("identity.json")!.Open());
            var identity = await reader.ReadToEndAsync();
            Assert.Contains(user.Email, identity);
            Assert.DoesNotContain("passwordHash", identity, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("tokenHash", identity, StringComparison.OrdinalIgnoreCase);

            using var stranger = E2EFixture.WithToken(factory.CreateClient(), await LoginOnAsync(factory, other));
            Assert.Equal(HttpStatusCode.NotFound, (await stranger.GetAsync($"{Exports}/{id}/download")).StatusCode);
        }

        [SqlServerFact]
        public async Task Pending_deletion_blocks_the_account_until_it_is_cancelled()
        {
            var user = await _fixture.RegisterAndLoginAsync();
            using var client = E2EFixture.WithToken(_fixture.CreateClient(), user.Token);

            var wrong = await client.PostAsJsonAsync(Deletion, new DeleteAccountRequest("not-the-password"), E2EFixture.Json);
            Assert.Equal(HttpStatusCode.BadRequest, wrong.StatusCode);

            var request = await client.PostAsJsonAsync(Deletion, new DeleteAccountRequest(user.Password), E2EFixture.Json);
            Assert.Equal(HttpStatusCode.Accepted, request.StatusCode);

            var blocked = await PutProfileAsync(client);
            Assert.Equal(HttpStatusCode.Forbidden, blocked.StatusCode);
            Assert.Equal("identity.account_pending_deletion", (await ReadAsync(blocked)).GetProperty("code").GetString());

            // signing in again stays possible, to cancel
            using var again = E2EFixture.WithToken(_fixture.CreateClient(), await _fixture.LoginAsync(user.Email, user.Password));
            Assert.Equal(HttpStatusCode.NoContent, (await again.DeleteAsync(Deletion)).StatusCode);
            Assert.Equal(HttpStatusCode.OK, (await PutProfileAsync(again)).StatusCode);
        }

        [SqlServerFact]
        public async Task After_the_grace_period_the_account_is_gone_and_the_email_is_free()
        {
            await using var factory = _fixture.CreateFactory(new Dictionary<string, string>
            {
                ["PersonalData:DeletionGracePeriod"] = "00:00:01",
                ["PersonalData:DeletionInterval"] = "00:00:01",
                ["PersonalData:DeletionSafetyDelay"] = "00:00:00",
            });
            var user = await _fixture.RegisterAndLoginAsync();
            using var client = E2EFixture.WithToken(factory.CreateClient(), await LoginOnAsync(factory, user));

            var request = await client.PostAsJsonAsync(Deletion, new DeleteAccountRequest(user.Password), E2EFixture.Json);
            Assert.Equal(HttpStatusCode.Accepted, request.StatusCode);

            // the old access token stops working once the user is deleted
            await EventuallyAsync(async () => (await client.GetAsync(Deletion)).StatusCode == HttpStatusCode.Unauthorized);

            using var anonymous = factory.CreateClient();
            var login = await anonymous.PostAsJsonAsync(
                "/api/v1/identity/login", new LoginRequest(user.Email, user.Password), E2EFixture.Json);
            Assert.Equal(HttpStatusCode.Unauthorized, login.StatusCode);

            var register = await anonymous.PostAsJsonAsync(
                "/api/v1/identity/register",
                new RegisterUserRequest(user.Email, user.Password, "Again", "en", "UTC"),
                E2EFixture.Json);
            Assert.Equal(HttpStatusCode.Created, register.StatusCode);
        }

        private static async Task<string> LoginOnAsync(MahyarApiFactory factory, TestUser user)
        {
            using var client = factory.CreateClient();
            var response = await client.PostAsJsonAsync(
                "/api/v1/identity/login", new LoginRequest(user.Email, user.Password), E2EFixture.Json);
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            var body = await response.Content.ReadFromJsonAsync<LoginResponse>(E2EFixture.Json);
            Assert.NotNull(body);

            return body.AccessToken;
        }

        private static Task<HttpResponseMessage> PutProfileAsync(HttpClient client) =>
            client.PutAsJsonAsync(
                Profile,
                new { displayName = "Sara", bio = (string?)null, avatarUrl = (string?)null },
                E2EFixture.Json);

        private static async Task<JsonElement> ReadAsync(HttpResponseMessage response)
        {
            using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
            return document.RootElement.Clone();
        }

        private static async Task EventuallyAsync(Func<Task<bool>> condition)
        {
            for (var attempt = 0; attempt < 60; attempt++)
            {
                if (await condition())
                {
                    return;
                }

                await Task.Delay(500);
            }

            Assert.Fail("The expected state was not reached in 30 seconds.");
        }
    }
}
