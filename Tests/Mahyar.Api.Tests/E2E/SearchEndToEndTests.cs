using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace Mahyar.Api.Tests.E2E
{
    /// <summary>UC-32 and UC-53 on a real SQL Server (without Full-Text the search uses the fallback).</summary>
    [Collection(E2ECollection.Name)]
    public class SearchEndToEndTests
    {
        private const string Admin = "/api/v1/content/translations";
        private const string Revisions = "/api/v1/content/revisions";
        private const string Rebuild = "/api/v1/content/search/rebuild";

        private readonly E2EFixture _fixture;

        public SearchEndToEndTests(E2EFixture fixture)
        {
            _fixture = fixture;
        }

        private async Task<HttpClient> AdministratorAsync()
        {
            var user = await _fixture.RegisterAndLoginAsync();
            await _fixture.MakeContentAdministratorAsync(user.Email);

            return E2EFixture.WithToken(_fixture.CreateClient(), await _fixture.LoginAsync(user.Email, user.Password));
        }

        // letters only, so that the word is a word for the search
        private static string Token() => new(Guid.NewGuid().ToString("N").Select(c => (char)('a' + (c % 26))).ToArray());

        private static object Translation(string version, string token) => new
        {
            language = "fa",
            name = "Search test " + token,
            publisher = "Test",
            sourceName = "e2e-search",
            sourceUrl = "https://example.test",
            version,
            verses = new[] { (1, 7), (2, 3) }
                .SelectMany(s => Enumerable.Range(1, s.Item2).Select(v => new { surah = s.Item1, verse = v, text = $"{token} verse {s.Item1} {v}" }))
                .ToArray(),
        };

        [SqlServerFact]
        public async Task Quran_text_and_published_translations_can_be_searched_and_corrections_reach_the_index()
        {
            using var author = await AdministratorAsync();
            using var reviewer = await AdministratorAsync();
            using var anonymous = _fixture.CreateClient();
            var token = Token();
            var corrected = Token();

            // UC-53 rebuild, then the Quran text (fixture: "text 1:1" ...) is found, in verse order, with paging
            var rebuilt = await ReadAsync(await author.PostAsync(Rebuild, null));
            Assert.True(rebuilt.GetProperty("quranVerses").GetInt32() >= 10);

            var quran = await SearchAsync(anonymous, "text", "kind=Quran");
            Assert.Equal(10, quran.GetProperty("items").GetArrayLength());
            Assert.Equal(1, quran.GetProperty("items")[0].GetProperty("surah").GetInt32());
            Assert.Equal(JsonValueKind.Null, quran.GetProperty("nextOffset").ValueKind);

            var firstPage = await SearchAsync(anonymous, "text", "kind=Quran&limit=3");
            Assert.Equal(3, firstPage.GetProperty("items").GetArrayLength());
            Assert.Equal(3, firstPage.GetProperty("nextOffset").GetInt32());
            var secondPage = await SearchAsync(anonymous, "text", "kind=Quran&limit=3&offset=3");
            Assert.Equal(1, secondPage.GetProperty("items")[0].GetProperty("surah").GetInt32());
            Assert.Equal(4, secondPage.GetProperty("items")[0].GetProperty("verse").GetInt32());

            // a translation is searchable only after it is published
            var import = await author.PostAsJsonAsync($"{Admin}/import", Translation("v" + Guid.NewGuid().ToString("N"), token), E2EFixture.Json);
            var id = (await ReadAsync(import)).GetProperty("id").GetGuid();
            Assert.Equal(0, (await SearchAsync(anonymous, token)).GetProperty("items").GetArrayLength());

            await reviewer.PostAsJsonAsync($"{Admin}/{id}/review", new { approve = true }, E2EFixture.Json);
            await reviewer.PostAsync($"{Admin}/{id}/publish", null);

            var found = await SearchAsync(anonymous, token.ToUpperInvariant());
            Assert.Equal(10, found.GetProperty("items").GetArrayLength());
            Assert.Equal("Translation", found.GetProperty("items")[0].GetProperty("kind").GetString());
            Assert.Equal(id, found.GetProperty("items")[0].GetProperty("sourceId").GetGuid());
            Assert.Equal(1, (await SearchAsync(anonymous, $"{token} verse 2 3", $"sourceId={id}")).GetProperty("items").GetArrayLength());

            // UC-52 + UC-53: a correction replaces the indexed text once it is applied
            var create = await author.PostAsJsonAsync(Revisions, new
            {
                kind = "Translation",
                targetId = id,
                reason = "typo",
                changes = new[] { new { surah = 1, verse = 1, newText = $"{corrected} fixed" } },
            }, E2EFixture.Json);
            var revisionId = (await ReadAsync(create)).GetProperty("revision").GetProperty("id").GetGuid();
            Assert.Equal(0, (await SearchAsync(anonymous, corrected)).GetProperty("items").GetArrayLength());

            await reviewer.PostAsJsonAsync($"{Revisions}/{revisionId}/review", new { approve = true }, E2EFixture.Json);
            await reviewer.PostAsync($"{Revisions}/{revisionId}/apply", null);

            Assert.Equal(1, (await SearchAsync(anonymous, corrected)).GetProperty("items").GetArrayLength());
            Assert.Equal(9, (await SearchAsync(anonymous, token)).GetProperty("items").GetArrayLength());
        }

        [SqlServerFact]
        public async Task Search_checks_its_input_and_rebuilding_is_for_administrators()
        {
            var user = await _fixture.RegisterAndLoginAsync();
            using var ordinary = E2EFixture.WithToken(_fixture.CreateClient(), user.Token);
            using var anonymous = _fixture.CreateClient();

            Assert.Equal(HttpStatusCode.BadRequest, (await anonymous.GetAsync("/api/v1/search")).StatusCode);
            Assert.Equal(HttpStatusCode.BadRequest, (await anonymous.GetAsync("/api/v1/search?q=a")).StatusCode);
            Assert.Equal(HttpStatusCode.BadRequest, (await anonymous.GetAsync("/api/v1/search?q=ab&limit=51")).StatusCode);
            Assert.Equal(HttpStatusCode.BadRequest, (await anonymous.GetAsync("/api/v1/search?q=ab&offset=-1")).StatusCode);
            Assert.Equal(HttpStatusCode.BadRequest, (await anonymous.GetAsync("/api/v1/search?q=a+b+c+d+e+f+g+h+i")).StatusCode);

            Assert.Equal(HttpStatusCode.Forbidden, (await ordinary.PostAsync(Rebuild, null)).StatusCode);
            Assert.Equal(HttpStatusCode.Unauthorized, (await anonymous.PostAsync(Rebuild, null)).StatusCode);
        }

        private static async Task<JsonElement> SearchAsync(HttpClient client, string text, string? extra = null)
        {
            var response = await client.GetAsync($"/api/v1/search?q={Uri.EscapeDataString(text)}" + (extra is null ? "" : "&" + extra));
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);

            return await ReadAsync(response);
        }

        private static async Task<JsonElement> ReadAsync(HttpResponseMessage response)
        {
            using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
            return document.RootElement.Clone();
        }
    }
}
