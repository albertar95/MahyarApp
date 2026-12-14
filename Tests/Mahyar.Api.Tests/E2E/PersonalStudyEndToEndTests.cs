using System.IO.Compression;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Mahyar.Api.Endpoints;
using Mahyar.Domain.PersonalStudy;
using Mahyar.Domain.SharedKernel;
using Mahyar.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Mahyar.Api.Tests.E2E
{
    /// <summary>UC-12 to UC-19 against the real API and a real SQL Server (skipped without ConnectionStrings__Mahyar).</summary>
    [Collection(E2ECollection.Name)]
    public class PersonalStudyEndToEndTests
    {
        private const string Collections = "/api/v1/study/collections";
        private const string Bookmarks = "/api/v1/study/bookmarks";
        private const string Notes = "/api/v1/study/notes";
        private const string Highlights = "/api/v1/study/highlights";

        private readonly E2EFixture _fixture;

        public PersonalStudyEndToEndTests(E2EFixture fixture)
        {
            _fixture = fixture;
        }

        [SqlServerFact]
        public async Task Bookmarks_are_saved_once_moved_between_collections_and_removed()
        {
            using var client = await SignedInClientAsync();

            var first = await client.PostAsJsonAsync(Bookmarks, new BookmarkVerseRequest(1, 2, null), E2EFixture.Json);
            Assert.Equal(HttpStatusCode.Created, first.StatusCode);
            var bookmark = await ReadAsync(first);
            var bookmarkId = bookmark.GetProperty("id").GetGuid();
            var defaultId = bookmark.GetProperty("collectionId").GetGuid();

            var repeat = await client.PostAsJsonAsync(Bookmarks, new BookmarkVerseRequest(1, 2, null), E2EFixture.Json);
            Assert.Equal(HttpStatusCode.OK, repeat.StatusCode);
            Assert.Equal(bookmarkId, (await ReadAsync(repeat)).GetProperty("id").GetGuid());

            var missing = await client.PostAsJsonAsync(Bookmarks, new BookmarkVerseRequest(1, 8, null), E2EFixture.Json);
            Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);

            var create = await client.PostAsJsonAsync(Collections, new CreateCollectionRequest("  Later "), E2EFixture.Json);
            Assert.Equal(HttpStatusCode.Created, create.StatusCode);
            var created = await ReadAsync(create);
            Assert.Equal("Later", created.GetProperty("name").GetString());
            var laterId = created.GetProperty("id").GetGuid();

            var move = await client.PostAsJsonAsync(
                $"{Bookmarks}/{bookmarkId}/move", new MoveBookmarkRequest(laterId), E2EFixture.Json);
            Assert.Equal(HttpStatusCode.OK, move.StatusCode);

            var collections = await ItemsAsync(client, Collections);
            Assert.Equal(2, collections.Count);
            Assert.Equal(defaultId, collections[0].GetProperty("id").GetGuid());
            Assert.Equal(0, collections[0].GetProperty("bookmarkCount").GetInt32());
            Assert.Equal(1, collections[1].GetProperty("bookmarkCount").GetInt32());

            var moved = Assert.Single(await ItemsAsync(client, $"{Collections}/{laterId}/bookmarks"));
            Assert.Equal(bookmarkId, moved.GetProperty("id").GetGuid());
            Assert.Equal(2, moved.GetProperty("verse").GetInt32());

            // the same verse may be in two collections, but not twice in one, also not by a move
            var again = await client.PostAsJsonAsync(Bookmarks, new BookmarkVerseRequest(1, 2, null), E2EFixture.Json);
            Assert.Equal(HttpStatusCode.Created, again.StatusCode);
            var clash = await client.PostAsJsonAsync(
                $"{Bookmarks}/{bookmarkId}/move", new MoveBookmarkRequest(defaultId), E2EFixture.Json);
            Assert.Equal(HttpStatusCode.Conflict, clash.StatusCode);

            Assert.Equal(HttpStatusCode.NoContent, (await client.DeleteAsync($"{Bookmarks}/{bookmarkId}")).StatusCode);
            Assert.Equal(HttpStatusCode.NotFound, (await client.DeleteAsync($"{Bookmarks}/{bookmarkId}")).StatusCode);
            Assert.Empty(await ItemsAsync(client, $"{Collections}/{laterId}/bookmarks"));
        }

        [SqlServerFact]
        public async Task Notes_and_highlights_can_be_changed_filtered_and_removed()
        {
            using var client = await SignedInClientAsync();

            var add = await client.PostAsJsonAsync(Notes, new AddNoteRequest(2, 1, "first"), E2EFixture.Json);
            Assert.Equal(HttpStatusCode.Created, add.StatusCode);
            var noteId = (await ReadAsync(add)).GetProperty("id").GetGuid();

            var update = await client.PutAsJsonAsync($"{Notes}/{noteId}", new UpdateNoteRequest("second"), E2EFixture.Json);
            Assert.Equal(HttpStatusCode.OK, update.StatusCode);

            var note = Assert.Single(await ItemsAsync(client, $"{Notes}?surah=2&verse=1"));
            Assert.Equal("second", note.GetProperty("content").GetString());
            Assert.Empty(await ItemsAsync(client, $"{Notes}?surah=1"));
            Assert.Equal(HttpStatusCode.BadRequest, (await client.GetAsync($"{Notes}?verse=1")).StatusCode);

            var empty = await client.PostAsJsonAsync(Notes, new AddNoteRequest(2, 1, " "), E2EFixture.Json);
            Assert.Equal(HttpStatusCode.BadRequest, empty.StatusCode);

            Assert.Equal(HttpStatusCode.NoContent, (await client.DeleteAsync($"{Notes}/{noteId}")).StatusCode);
            Assert.Equal(HttpStatusCode.NotFound, (await client.DeleteAsync($"{Notes}/{noteId}")).StatusCode);
            Assert.Empty(await ItemsAsync(client, Notes));

            // two pages of one item; a verse number that would wrap around in the database is rejected
            await client.PostAsJsonAsync(Notes, new AddNoteRequest(1, 1, "a"), E2EFixture.Json);
            await client.PostAsJsonAsync(Notes, new AddNoteRequest(1, 2, "b"), E2EFixture.Json);
            var page = await ReadAsync(await client.GetAsync($"{Notes}?limit=1"));
            Assert.Equal("a", page.GetProperty("items")[0].GetProperty("content").GetString());
            var cursor = Uri.EscapeDataString(page.GetProperty("nextCursor").GetString()!);
            var next = await ReadAsync(await client.GetAsync($"{Notes}?limit=1&cursor={cursor}"));
            Assert.Equal("b", next.GetProperty("items")[0].GetProperty("content").GetString());
            Assert.Equal(JsonValueKind.Null, next.GetProperty("nextCursor").ValueKind);
            Assert.Equal(HttpStatusCode.BadRequest, (await client.GetAsync($"{Notes}?surah=1&verse=65537")).StatusCode);
            var wrapped = await client.PostAsJsonAsync(Bookmarks, new BookmarkVerseRequest(1, 65537, null), E2EFixture.Json);
            Assert.Equal(HttpStatusCode.BadRequest, wrapped.StatusCode);

            // the fixture's verse 2:1 is "text 2:1" (8 characters)
            var tooLong = await client.PostAsJsonAsync(
                Highlights, new HighlightVerseRequest(2, 1, 0, 9, "Yellow"), E2EFixture.Json);
            Assert.Equal(HttpStatusCode.BadRequest, tooLong.StatusCode);
            Assert.Equal("study.highlight_range_invalid", (await ReadAsync(tooLong)).GetProperty("code").GetString());

            var highlight = await client.PostAsJsonAsync(
                Highlights, new HighlightVerseRequest(2, 1, 0, 8, "Yellow"), E2EFixture.Json);
            Assert.Equal(HttpStatusCode.Created, highlight.StatusCode);
            var highlightId = (await ReadAsync(highlight)).GetProperty("id").GetGuid();

            var recolor = await client.PutAsJsonAsync(
                $"{Highlights}/{highlightId}", new ChangeHighlightColorRequest("Green"), E2EFixture.Json);
            Assert.Equal(HttpStatusCode.OK, recolor.StatusCode);

            var listed = Assert.Single(await ItemsAsync(client, $"{Highlights}?surah=2"));
            Assert.Equal("Green", listed.GetProperty("color").GetString());

            Assert.Equal(HttpStatusCode.NoContent, (await client.DeleteAsync($"{Highlights}/{highlightId}")).StatusCode);
            Assert.Empty(await ItemsAsync(client, Highlights));
        }

        [SqlServerFact]
        public async Task Study_data_is_visible_to_its_owner_only()
        {
            using var owner = await SignedInClientAsync();
            using var stranger = await SignedInClientAsync();

            var bookmark = await ReadAsync(
                await owner.PostAsJsonAsync(Bookmarks, new BookmarkVerseRequest(1, 1, null), E2EFixture.Json));
            var note = await ReadAsync(await owner.PostAsJsonAsync(Notes, new AddNoteRequest(1, 1, "mine"), E2EFixture.Json));
            var highlight = await ReadAsync(
                await owner.PostAsJsonAsync(Highlights, new HighlightVerseRequest(1, 1, 0, 4, "Blue"), E2EFixture.Json));

            var collectionId = bookmark.GetProperty("collectionId").GetGuid();
            var noteId = note.GetProperty("id").GetGuid();
            var highlightId = highlight.GetProperty("id").GetGuid();

            Assert.Empty(await ItemsAsync(stranger, Collections));
            Assert.Empty(await ItemsAsync(stranger, Notes));
            Assert.Empty(await ItemsAsync(stranger, Highlights));
            Assert.Equal(HttpStatusCode.NotFound, (await stranger.GetAsync($"{Collections}/{collectionId}/bookmarks")).StatusCode);
            Assert.Equal(HttpStatusCode.NotFound,
                (await stranger.DeleteAsync($"{Bookmarks}/{bookmark.GetProperty("id").GetGuid()}")).StatusCode);
            Assert.Equal(HttpStatusCode.NotFound, (await stranger.DeleteAsync($"{Notes}/{noteId}")).StatusCode);
            Assert.Equal(HttpStatusCode.NotFound, (await stranger.DeleteAsync($"{Highlights}/{highlightId}")).StatusCode);

            using var anonymous = _fixture.CreateClient();
            Assert.Equal(HttpStatusCode.Unauthorized, (await anonymous.GetAsync(Notes)).StatusCode);
        }

        [SqlServerFact]
        public async Task Study_data_is_exported_and_then_deleted_with_the_account()
        {
            await using var factory = _fixture.CreateFactory(new Dictionary<string, string>
            {
                ["PersonalData:ExportInterval"] = "00:00:01",
                ["PersonalData:DeletionGracePeriod"] = "00:00:01",
                ["PersonalData:DeletionInterval"] = "00:00:01",
                ["PersonalData:DeletionSafetyDelay"] = "00:00:00",
            });
            var user = await _fixture.RegisterAndLoginAsync();

            // each factory has its own signing key, so log in on this one
            using var anonymous = factory.CreateClient();
            var login = await anonymous.PostAsJsonAsync(
                "/api/v1/identity/login", new LoginRequest(user.Email, user.Password), E2EFixture.Json);
            var token = (await ReadAsync(login)).GetProperty("accessToken").GetString()!;
            using var client = E2EFixture.WithToken(factory.CreateClient(), token);

            await client.PostAsJsonAsync(Bookmarks, new BookmarkVerseRequest(1, 3, null), E2EFixture.Json);
            await client.PostAsJsonAsync(Notes, new AddNoteRequest(1, 3, "exported note"), E2EFixture.Json);
            await client.PostAsJsonAsync(Highlights, new HighlightVerseRequest(1, 3, 0, 4, "Pink"), E2EFixture.Json);

            const string exports = "/api/v1/users/me/exports";
            var request = await client.PostAsync(exports, null);
            Assert.Equal(HttpStatusCode.Accepted, request.StatusCode);
            var exportId = (await ReadAsync(request)).GetProperty("id").GetGuid();
            await EventuallyAsync(async () =>
                (await ReadAsync(await client.GetAsync(exports)))[0].GetProperty("status").GetString() == "Ready");

            var download = await client.GetAsync($"{exports}/{exportId}/download");
            using (var archive = new ZipArchive(await download.Content.ReadAsStreamAsync(), ZipArchiveMode.Read))
            using (var reader = new StreamReader(archive.GetEntry("study.json")!.Open()))
            {
                var study = await reader.ReadToEndAsync();
                Assert.Contains("exported note", study);
                Assert.Contains("Pink", study);
            }

            var delete = await client.PostAsJsonAsync(
                "/api/v1/users/me/deletion", new DeleteAccountRequest(user.Password), E2EFixture.Json);
            Assert.Equal(HttpStatusCode.Accepted, delete.StatusCode);
            await EventuallyAsync(async () =>
                (await client.GetAsync("/api/v1/users/me/deletion")).StatusCode == HttpStatusCode.Unauthorized);

            using var scope = factory.Services.CreateScope();
            var context = scope.ServiceProvider.GetRequiredService<MahyarDbContext>();
            var userId = UserId.From(user.UserId);
            Assert.False(await context.Set<Collection>().AnyAsync(c => c.UserId == userId));
            Assert.False(await context.Set<Note>().AnyAsync(n => n.UserId == userId));
            Assert.False(await context.Set<Highlight>().AnyAsync(h => h.UserId == userId));
        }

        private async Task<HttpClient> SignedInClientAsync()
        {
            var user = await _fixture.RegisterAndLoginAsync();
            return E2EFixture.WithToken(_fixture.CreateClient(), user.Token);
        }

        private static async Task<List<JsonElement>> ItemsAsync(HttpClient client, string url)
        {
            var response = await client.GetAsync(url);
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            return (await ReadAsync(response)).GetProperty("items").EnumerateArray().ToList();
        }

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
