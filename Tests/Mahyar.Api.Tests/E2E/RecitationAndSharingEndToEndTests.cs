using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace Mahyar.Api.Tests.E2E
{
    /// <summary>UC-09, UC-10 and UC-11 on a real SQL Server.</summary>
    [Collection(E2ECollection.Name)]
    public class RecitationAndSharingEndToEndTests
    {
        private const string Admin = "/api/v1/content/recitations";
        private const string Reader = "/api/v1/recitations";

        private readonly E2EFixture _fixture;

        public RecitationAndSharingEndToEndTests(E2EFixture fixture)
        {
            _fixture = fixture;
        }

        private async Task<HttpClient> AdministratorAsync()
        {
            var user = await _fixture.RegisterAndLoginAsync();
            await _fixture.MakeContentAdministratorAsync(user.Email);

            return E2EFixture.WithToken(_fixture.CreateClient(), await _fixture.LoginAsync(user.Email, user.Password));
        }

        private static object Body(string name, string template = "https://audio.example/{surah3}{verse3}.mp3") => new
        {
            reciterName = name,
            urlTemplate = template,
            sourceName = "Test source",
            sourceUrl = "https://source.example",
            licenceNote = "Personal use only",
        };

        [SqlServerFact]
        public async Task A_registered_recitation_gives_the_audio_address_of_a_verse()
        {
            using var admin = await AdministratorAsync();
            using var anonymous = _fixture.CreateClient();
            var name = "Reciter " + Guid.NewGuid().ToString("N");

            var create = await admin.PostAsJsonAsync(Admin, Body(name), E2EFixture.Json);
            Assert.Equal(HttpStatusCode.Created, create.StatusCode);
            var id = (await ReadAsync(create)).GetProperty("id").GetGuid();

            Assert.Equal(HttpStatusCode.Conflict, (await admin.PostAsJsonAsync(Admin, Body(name), E2EFixture.Json)).StatusCode);
            Assert.Equal(HttpStatusCode.BadRequest, (await admin.PostAsJsonAsync(Admin, Body("x" + name, "http://insecure.example/{surah}/{verse}"), E2EFixture.Json)).StatusCode);
            Assert.Equal(HttpStatusCode.BadRequest, (await admin.PostAsJsonAsync(Admin, Body("y" + name, "https://audio.example/none.mp3"), E2EFixture.Json)).StatusCode);

            var listed = await ReadAsync(await anonymous.GetAsync(Reader));
            Assert.Contains(listed.GetProperty("items").EnumerateArray(), item => item.GetProperty("id").GetGuid() == id);

            var audio = await ReadAsync(await anonymous.GetAsync($"{Reader}/{id}/surahs/2/verses/3"));
            Assert.Equal("https://audio.example/002003.mp3", audio.GetProperty("audioUrl").GetString());
            Assert.Equal(name, audio.GetProperty("reciterName").GetString());
            Assert.Equal("Personal use only", audio.GetProperty("licenceNote").GetString());

            Assert.Equal(HttpStatusCode.BadRequest, (await anonymous.GetAsync($"{Reader}/{id}/surahs/115/verses/1")).StatusCode);
            Assert.Equal(HttpStatusCode.NotFound, (await anonymous.GetAsync($"{Reader}/{Guid.NewGuid()}/surahs/1/verses/1")).StatusCode);

            // an inactive recitation is neither listed nor played
            Assert.Equal(HttpStatusCode.OK, (await admin.PostAsync($"{Admin}/{id}/deactivate", null)).StatusCode);
            Assert.DoesNotContain((await ReadAsync(await anonymous.GetAsync(Reader))).GetProperty("items").EnumerateArray(),
                item => item.GetProperty("id").GetGuid() == id);
            Assert.Equal(HttpStatusCode.NotFound, (await anonymous.GetAsync($"{Reader}/{id}/surahs/1/verses/1")).StatusCode);
            Assert.Contains((await ReadAsync(await admin.GetAsync(Admin))).GetProperty("items").EnumerateArray(),
                item => item.GetProperty("id").GetGuid() == id);

            Assert.Equal(HttpStatusCode.OK, (await admin.PostAsync($"{Admin}/{id}/activate", null)).StatusCode);
            Assert.Equal(HttpStatusCode.OK, (await anonymous.GetAsync($"{Reader}/{id}/surahs/1/verses/1")).StatusCode);
        }

        [SqlServerFact]
        public async Task Only_administrators_register_recitations()
        {
            var user = await _fixture.RegisterAndLoginAsync();
            using var ordinary = E2EFixture.WithToken(_fixture.CreateClient(), user.Token);
            using var anonymous = _fixture.CreateClient();

            Assert.Equal(HttpStatusCode.Forbidden, (await ordinary.PostAsJsonAsync(Admin, Body("A"), E2EFixture.Json)).StatusCode);
            Assert.Equal(HttpStatusCode.Forbidden, (await ordinary.GetAsync(Admin)).StatusCode);
            Assert.Equal(HttpStatusCode.Unauthorized, (await anonymous.GetAsync(Admin)).StatusCode);
        }

        [SqlServerFact]
        public async Task A_verse_can_be_copied_and_shared_with_its_text_unchanged()
        {
            using var anonymous = _fixture.CreateClient();

            // the fixture's Quran has the text "text 1:1" for surah 1, verse 1
            var copy = await ReadAsync(await anonymous.GetAsync("/api/v1/verses/1/1/copy"));
            Assert.Equal("1:1", copy.GetProperty("reference").GetString());
            Assert.Equal("text 1:1", copy.GetProperty("arabicText").GetString());
            Assert.Equal("text 1:1", copy.GetProperty("text").GetString());
            Assert.Equal(JsonValueKind.Null, copy.GetProperty("translationText").ValueKind);

            var share = await ReadAsync(await anonymous.GetAsync("/api/v1/verses/1/1/share"));
            Assert.Equal("1:1", share.GetProperty("reference").GetString());
            Assert.Contains("text 1:1", share.GetProperty("text").GetString());
            Assert.Contains("1:1", share.GetProperty("text").GetString());

            Assert.Equal(HttpStatusCode.NotFound, (await anonymous.GetAsync("/api/v1/verses/1/1/copy?translationId=" + Guid.NewGuid())).StatusCode);
            Assert.Equal(HttpStatusCode.BadRequest, (await anonymous.GetAsync("/api/v1/verses/115/1/copy")).StatusCode);
            Assert.Equal(HttpStatusCode.NotFound, (await anonymous.GetAsync("/api/v1/verses/3/1/share")).StatusCode);
        }

        [SqlServerFact]
        public async Task A_published_translation_is_added_with_its_credit()
        {
            using var author = await AdministratorAsync();
            using var reviewer = await AdministratorAsync();
            using var anonymous = _fixture.CreateClient();
            var token = "tr" + Guid.NewGuid().ToString("N");

            var import = await author.PostAsJsonAsync("/api/v1/content/translations/import", new
            {
                language = "fa",
                name = "Share test",
                publisher = "Test",
                sourceName = "share-source",
                sourceUrl = "https://example.test",
                version = token,
                verses = new[] { (1, 7), (2, 3) }
                    .SelectMany(s => Enumerable.Range(1, s.Item2).Select(v => new { surah = s.Item1, verse = v, text = $"{token} {s.Item1}:{v}" }))
                    .ToArray(),
            }, E2EFixture.Json);
            var id = (await ReadAsync(import)).GetProperty("id").GetGuid();
            await reviewer.PostAsJsonAsync($"/api/v1/content/translations/{id}/review", new { approve = true }, E2EFixture.Json);
            await reviewer.PostAsync($"/api/v1/content/translations/{id}/publish", null);

            var copy = await ReadAsync(await anonymous.GetAsync($"/api/v1/verses/1/2/copy?translationId={id}"));
            Assert.Equal($"{token} 1:2", copy.GetProperty("translationText").GetString());
            Assert.Equal($"text 1:2\n{token} 1:2", copy.GetProperty("text").GetString());

            var share = (await ReadAsync(await anonymous.GetAsync($"/api/v1/verses/1/2/share?translationId={id}"))).GetProperty("text").GetString();
            Assert.Contains($"{token} 1:2", share);
            Assert.Contains("Share test (share-source)", share);
        }

        private static async Task<JsonElement> ReadAsync(HttpResponseMessage response)
        {
            using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
            return document.RootElement.Clone();
        }
    }
}
