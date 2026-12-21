using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace Mahyar.Api.Tests.E2E
{
    /// <summary>UC-52 on a real SQL Server: correct a published translation with a second person's review.</summary>
    [Collection(E2ECollection.Name)]
    public class ContentRevisionEndToEndTests
    {
        private const string Admin = "/api/v1/content/translations";
        private const string Revisions = "/api/v1/content/revisions";
        private const string Reader = "/api/v1/translations";

        private readonly E2EFixture _fixture;

        public ContentRevisionEndToEndTests(E2EFixture fixture)
        {
            _fixture = fixture;
        }

        private static object Body(string version) => new
        {
            language = "fa",
            name = "Revision test",
            publisher = "Test",
            sourceName = "e2e-revisions",
            sourceUrl = "https://example.test",
            version,
            verses = new[] { (1, 7), (2, 3) }
                .SelectMany(s => Enumerable.Range(1, s.Item2).Select(v => new { surah = s.Item1, verse = v, text = $"old {s.Item1}:{v}" }))
                .ToArray(),
        };

        private async Task<HttpClient> AdministratorAsync()
        {
            var user = await _fixture.RegisterAndLoginAsync();
            await _fixture.MakeContentAdministratorAsync(user.Email);

            return E2EFixture.WithToken(_fixture.CreateClient(), await _fixture.LoginAsync(user.Email, user.Password));
        }

        private static object Revision(Guid id, params (int Surah, int Verse, string Text)[] changes) => new
        {
            kind = "Translation",
            targetId = id,
            reason = "typo",
            changes = changes.Select(c => new { surah = c.Surah, verse = c.Verse, newText = c.Text }).ToArray(),
        };

        [SqlServerFact]
        public async Task A_published_translation_is_corrected_after_a_second_person_approves()
        {
            using var author = await AdministratorAsync();
            using var reviewer = await AdministratorAsync();
            using var anonymous = _fixture.CreateClient();

            var import = await author.PostAsJsonAsync($"{Admin}/import", Body("v" + Guid.NewGuid().ToString("N")), E2EFixture.Json);
            var id = (await ReadAsync(import)).GetProperty("id").GetGuid();

            // an unpublished translation cannot be corrected yet
            Assert.Equal(HttpStatusCode.NotFound,
                (await author.PostAsJsonAsync(Revisions, Revision(id, (1, 1, "new 1:1")), E2EFixture.Json)).StatusCode);

            await reviewer.PostAsJsonAsync($"{Admin}/{id}/review", new { approve = true }, E2EFixture.Json);
            Assert.Equal(HttpStatusCode.OK, (await reviewer.PostAsync($"{Admin}/{id}/publish", null)).StatusCode);

            // validation
            Assert.Equal(HttpStatusCode.BadRequest,
                (await author.PostAsJsonAsync(Revisions, Revision(id), E2EFixture.Json)).StatusCode);
            Assert.Equal(HttpStatusCode.BadRequest,
                (await author.PostAsJsonAsync(Revisions, Revision(id, (1, 1, "old 1:1")), E2EFixture.Json)).StatusCode);
            Assert.Equal(HttpStatusCode.BadRequest,
                (await author.PostAsJsonAsync(Revisions, Revision(id, (2, 4, "x")), E2EFixture.Json)).StatusCode);
            Assert.Equal(HttpStatusCode.BadRequest,
                (await author.PostAsJsonAsync(Revisions, Revision(id, (1, 1, "a"), (1, 1, "b")), E2EFixture.Json)).StatusCode);

            var create = await author.PostAsJsonAsync(Revisions, Revision(id, (1, 1, "new 1:1"), (2, 3, "new 2:3")), E2EFixture.Json);
            Assert.Equal(HttpStatusCode.Created, create.StatusCode);
            var detail = await ReadAsync(create);
            var revisionId = detail.GetProperty("revision").GetProperty("id").GetGuid();
            Assert.Equal("old 1:1", detail.GetProperty("changes")[0].GetProperty("oldText").GetString());

            // only one unfinished revision at a time
            Assert.Equal(HttpStatusCode.Conflict,
                (await author.PostAsJsonAsync(Revisions, Revision(id, (1, 2, "other")), E2EFixture.Json)).StatusCode);

            // readers still see the old text until the revision is applied
            Assert.Equal("old 1:1", await VerseTextAsync(anonymous, id, 1, 1));

            // OD5 and order of steps
            Assert.Equal(HttpStatusCode.Conflict, (await author.PostAsJsonAsync($"{Revisions}/{revisionId}/review", new { approve = true }, E2EFixture.Json)).StatusCode);
            Assert.Equal(HttpStatusCode.Conflict, (await reviewer.PostAsync($"{Revisions}/{revisionId}/apply", null)).StatusCode);
            Assert.Equal(HttpStatusCode.OK, (await reviewer.PostAsJsonAsync($"{Revisions}/{revisionId}/review", new { approve = true }, E2EFixture.Json)).StatusCode);
            Assert.Equal("old 1:1", await VerseTextAsync(anonymous, id, 1, 1));

            var applied = await reviewer.PostAsync($"{Revisions}/{revisionId}/apply", null);
            Assert.Equal(HttpStatusCode.OK, applied.StatusCode);
            Assert.Equal("Applied", (await ReadAsync(applied)).GetProperty("status").GetString());
            Assert.Equal("new 1:1", await VerseTextAsync(anonymous, id, 1, 1));
            Assert.Equal("new 2:3", await VerseTextAsync(anonymous, id, 2, 3));
            Assert.Equal("old 1:2", await VerseTextAsync(anonymous, id, 1, 2));

            // the old text stays in the revision (audit)
            var view = await ReadAsync(await reviewer.GetAsync($"{Revisions}/{revisionId}"));
            Assert.Equal("old 2:3", view.GetProperty("changes")[1].GetProperty("oldText").GetString());
            Assert.Equal(1, (await ReadAsync(await reviewer.GetAsync($"{Revisions}?targetId={id}"))).GetProperty("items").GetArrayLength());

            // a finished revision no longer blocks the next one; a rejected one is final
            var next = await author.PostAsJsonAsync(Revisions, Revision(id, (1, 2, "new 1:2")), E2EFixture.Json);
            Assert.Equal(HttpStatusCode.Created, next.StatusCode);
            var nextId = (await ReadAsync(next)).GetProperty("revision").GetProperty("id").GetGuid();
            Assert.Equal(HttpStatusCode.BadRequest, (await reviewer.PostAsJsonAsync($"{Revisions}/{nextId}/review", new { approve = false }, E2EFixture.Json)).StatusCode);
            Assert.Equal(HttpStatusCode.OK, (await reviewer.PostAsJsonAsync($"{Revisions}/{nextId}/review", new { approve = false, notes = "no" }, E2EFixture.Json)).StatusCode);
            Assert.Equal(HttpStatusCode.Conflict, (await reviewer.PostAsync($"{Revisions}/{nextId}/apply", null)).StatusCode);

            // an approved revision can be rejected by a reviewer, and the content is free for a new revision
            var third = await author.PostAsJsonAsync(Revisions, Revision(id, (1, 3, "new 1:3")), E2EFixture.Json);
            var thirdId = (await ReadAsync(third)).GetProperty("revision").GetProperty("id").GetGuid();
            await reviewer.PostAsJsonAsync($"{Revisions}/{thirdId}/review", new { approve = true }, E2EFixture.Json);
            Assert.Equal(HttpStatusCode.OK, (await reviewer.PostAsJsonAsync($"{Revisions}/{thirdId}/review", new { approve = false, notes = "mistake" }, E2EFixture.Json)).StatusCode);
            Assert.Equal(HttpStatusCode.Created, (await author.PostAsJsonAsync(Revisions, Revision(id, (1, 3, "again")), E2EFixture.Json)).StatusCode);
            Assert.Equal("old 1:2", await VerseTextAsync(anonymous, id, 1, 2));
        }

        [SqlServerFact]
        public async Task Only_content_administrators_can_use_revisions()
        {
            var user = await _fixture.RegisterAndLoginAsync();
            using var ordinary = E2EFixture.WithToken(_fixture.CreateClient(), user.Token);
            using var anonymous = _fixture.CreateClient();

            Assert.Equal(HttpStatusCode.Forbidden, (await ordinary.GetAsync(Revisions)).StatusCode);
            Assert.Equal(HttpStatusCode.Forbidden, (await ordinary.PostAsJsonAsync(Revisions, Revision(Guid.NewGuid(), (1, 1, "x")), E2EFixture.Json)).StatusCode);
            Assert.Equal(HttpStatusCode.Unauthorized, (await anonymous.GetAsync(Revisions)).StatusCode);
        }

        private static async Task<string?> VerseTextAsync(HttpClient client, Guid id, int surah, int verse) =>
            (await ReadAsync(await client.GetAsync($"{Reader}/{id}/surahs/{surah}/verses/{verse}")))
                .GetProperty("verse").GetProperty("text").GetString();

        private static async Task<JsonElement> ReadAsync(HttpResponseMessage response)
        {
            using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
            return document.RootElement.Clone();
        }
    }
}
