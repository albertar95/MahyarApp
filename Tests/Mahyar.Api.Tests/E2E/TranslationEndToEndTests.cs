using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace Mahyar.Api.Tests.E2E
{
    /// <summary>Import, two-person review, publication and reading of a translation on a real SQL Server.</summary>
    [Collection(E2ECollection.Name)]
    public class TranslationEndToEndTests
    {
        private const string Admin = "/api/v1/content/translations";
        private const string Reader = "/api/v1/translations";

        private readonly E2EFixture _fixture;

        public TranslationEndToEndTests(E2EFixture fixture)
        {
            _fixture = fixture;
        }

        // the fixture's Quran has surah 1 with 7 verses and surah 2 with 3 verses
        private static object Body(string version, int skip = 0) => new
        {
            language = "fa",
            name = "Test translation",
            publisher = "Test publisher",
            sourceName = "e2e-source",
            sourceUrl = "https://example.test",
            version,
            verses = new[] { (1, 7), (2, 3) }
                .SelectMany(s => Enumerable.Range(1, s.Item2).Select(v => new { surah = s.Item1, verse = v, text = $"tr {s.Item1}:{v}", footnotes = (string?)null }))
                .Skip(skip)
                .ToArray(),
        };

        private async Task<HttpClient> AdministratorAsync()
        {
            var user = await _fixture.RegisterAndLoginAsync();
            await _fixture.MakeContentAdministratorAsync(user.Email);

            return E2EFixture.WithToken(_fixture.CreateClient(), await _fixture.LoginAsync(user.Email, user.Password));
        }

        [SqlServerFact]
        public async Task A_translation_is_reviewed_by_a_second_person_published_and_then_read()
        {
            using var author = await AdministratorAsync();
            using var reviewer = await AdministratorAsync();
            using var anonymous = _fixture.CreateClient();
            var version = "v" + Guid.NewGuid().ToString("N");

            var import = await author.PostAsJsonAsync($"{Admin}/import", Body(version), E2EFixture.Json);
            Assert.Equal(HttpStatusCode.Created, import.StatusCode);
            var created = await ReadAsync(import);
            var id = created.GetProperty("id").GetGuid();
            Assert.Equal("InReview", created.GetProperty("status").GetString());

            Assert.Equal(HttpStatusCode.Conflict, (await author.PostAsJsonAsync($"{Admin}/import", Body(version), E2EFixture.Json)).StatusCode);
            Assert.Equal(HttpStatusCode.BadRequest,
                (await author.PostAsJsonAsync($"{Admin}/import", Body(version + "x", skip: 1), E2EFixture.Json)).StatusCode);

            // not visible to readers before publication
            Assert.DoesNotContain(await IdsAsync(anonymous, Reader), listed => listed == id);
            Assert.Equal(HttpStatusCode.NotFound, (await anonymous.GetAsync($"{Reader}/{id}/surahs/2")).StatusCode);

            // OD5: the submitter cannot review; the reviewer must give notes to reject
            var approve = new ReviewBody(true, null);
            Assert.Equal(HttpStatusCode.Conflict, (await author.PostAsJsonAsync($"{Admin}/{id}/review", approve, E2EFixture.Json)).StatusCode);
            Assert.Equal(HttpStatusCode.Conflict, (await author.PostAsync($"{Admin}/{id}/publish", null)).StatusCode);
            Assert.Equal(HttpStatusCode.BadRequest,
                (await reviewer.PostAsJsonAsync($"{Admin}/{id}/review", new ReviewBody(false, null), E2EFixture.Json)).StatusCode);

            Assert.Equal(HttpStatusCode.OK, (await reviewer.PostAsJsonAsync($"{Admin}/{id}/review", approve, E2EFixture.Json)).StatusCode);
            var published = await reviewer.PostAsync($"{Admin}/{id}/publish", null);
            Assert.Equal(HttpStatusCode.OK, published.StatusCode);
            Assert.Equal("Published", (await ReadAsync(published)).GetProperty("status").GetString());

            // readers: list, surah, verse (UC-36, UC-08) and the verse page (UC-07)
            Assert.Contains(await IdsAsync(anonymous, Reader), listed => listed == id);
            var surah = await ReadAsync(await anonymous.GetAsync($"{Reader}/{id}/surahs/2"));
            Assert.Equal(3, surah.GetProperty("verses").GetArrayLength());
            Assert.Equal("e2e-source", surah.GetProperty("translation").GetProperty("sourceName").GetString());
            var verse = await ReadAsync(await anonymous.GetAsync($"{Reader}/{id}/surahs/1/verses/7"));
            Assert.Equal("tr 1:7", verse.GetProperty("verse").GetProperty("text").GetString());
            Assert.Equal(HttpStatusCode.NotFound, (await anonymous.GetAsync($"{Reader}/{id}/surahs/1/verses/8")).StatusCode);

            var page = await ReadAsync(await anonymous.GetAsync("/api/v1/quran/surahs/1/verses/1"));
            var shown = page.GetProperty("translations").EnumerateArray().Single(t => t.GetProperty("translationId").GetGuid() == id);
            Assert.Equal("tr 1:1", shown.GetProperty("text").GetString());
        }

        [SqlServerFact]
        public async Task Only_content_administrators_can_manage_translations()
        {
            var user = await _fixture.RegisterAndLoginAsync();
            using var ordinary = E2EFixture.WithToken(_fixture.CreateClient(), user.Token);
            using var anonymous = _fixture.CreateClient();

            Assert.Equal(HttpStatusCode.Forbidden, (await ordinary.GetAsync(Admin)).StatusCode);
            Assert.Equal(HttpStatusCode.Forbidden, (await ordinary.PostAsJsonAsync($"{Admin}/import", Body("v"), E2EFixture.Json)).StatusCode);
            Assert.Equal(HttpStatusCode.Unauthorized, (await anonymous.GetAsync(Admin)).StatusCode);
        }

        private sealed record ReviewBody(bool Approve, string? Notes);

        private static async Task<List<Guid>> IdsAsync(HttpClient client, string url) =>
            (await ReadAsync(await client.GetAsync(url))).GetProperty("items").EnumerateArray()
                .Select(item => item.GetProperty("id").GetGuid()).ToList();

        private static async Task<JsonElement> ReadAsync(HttpResponseMessage response)
        {
            using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
            return document.RootElement.Clone();
        }
    }
}
