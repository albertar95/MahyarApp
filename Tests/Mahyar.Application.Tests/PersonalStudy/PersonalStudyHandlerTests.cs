using Mahyar.Application.Common;
using Mahyar.Application.PersonalStudy;
using Mahyar.Application.Tests.Fakes;
using Mahyar.Application.Tests.QuranContent;
using Mahyar.Domain.PersonalStudy;
using Mahyar.Domain.SharedKernel;

namespace Mahyar.Application.Tests.PersonalStudy
{
    /// <summary>UC-12 to UC-19 handlers with in-memory fakes.</summary>
    public class PersonalStudyHandlerTests
    {
        private static readonly Guid User = Guid.NewGuid();
        private static readonly Guid Stranger = Guid.NewGuid();

        private readonly List<string> _calls = new();
        private readonly FakeUnitOfWork _unitOfWork;
        private readonly FakeCollectionRepository _collections = new();
        private readonly FakeNoteRepository _notes = new();
        private readonly FakeHighlightRepository _highlights = new();

        // the verse text is "Verse 1:1" (9 characters)
        private readonly FakeQuranReadQueries _quran = new() { Verse = FakeQuranReadQueries.CreateVerseDetail(1, 1) };

        public PersonalStudyHandlerTests()
        {
            _unitOfWork = new FakeUnitOfWork(_calls);
        }

        private Task<Uc12BookmarkVerseResult> BookmarkAsync(Guid user, Guid? collectionId = null, int verse = 1) =>
            new Uc12BookmarkVerseHandler(_collections, _quran, _unitOfWork, TimeProvider.System)
                .HandleAsync(new Uc12BookmarkVerseCommand(user, 1, verse, collectionId), CancellationToken.None);

        private Task<CollectionDto> CreateCollectionAsync(Guid user, string name) =>
            new Uc14CreateCollectionHandler(_collections, _unitOfWork, TimeProvider.System)
                .HandleAsync(new Uc14CreateCollectionCommand(user, name), CancellationToken.None);

        private Task<BookmarkDto> MoveAsync(Guid user, Guid bookmarkId, Guid targetId) =>
            new Uc15MoveBookmarkHandler(_collections, _unitOfWork)
                .HandleAsync(new Uc15MoveBookmarkCommand(user, bookmarkId, targetId), CancellationToken.None);

        private Task<NoteDto> AddNoteAsync(string content) =>
            new Uc16AddNoteHandler(_notes, _quran, _unitOfWork, TimeProvider.System)
                .HandleAsync(new Uc16AddNoteCommand(User, 1, 1, content), CancellationToken.None);

        private Task<NoteDto> UpdateNoteAsync(Guid user, Guid noteId, string content) =>
            new Uc17UpdateNoteHandler(_notes, _unitOfWork, TimeProvider.System)
                .HandleAsync(new Uc17UpdateNoteCommand(user, noteId, content), CancellationToken.None);

        private Task<bool> DeleteNoteAsync(Guid user, Guid noteId) =>
            new Uc18DeleteNoteHandler(_notes, _unitOfWork)
                .HandleAsync(new Uc18DeleteNoteCommand(user, noteId), CancellationToken.None);

        private Task<HighlightDto> HighlightAsync(int start, int end, string color = "yellow") =>
            new Uc19HighlightVerseHandler(_highlights, _quran, _unitOfWork, TimeProvider.System)
                .HandleAsync(new Uc19HighlightVerseCommand(User, 1, 1, start, end, color), CancellationToken.None);

        [Fact]
        public async Task First_bookmark_creates_the_default_collection_and_a_repeat_returns_the_same_bookmark()
        {
            var first = await BookmarkAsync(User);
            var second = await BookmarkAsync(User);

            Assert.True(first.Created);
            Assert.False(second.Created);
            Assert.Equal(first.Bookmark, second.Bookmark);
            var collection = Assert.Single(_collections.Items);
            Assert.True(collection.IsDefault);
            Assert.Single(collection.Bookmarks);
            Assert.Single(_calls);
        }

        [Fact]
        public async Task A_bookmark_that_loses_a_race_answers_with_the_bookmark_that_was_saved()
        {
            var winner = Collection.CreateDefault(CollectionId.New(), UserId.From(User), DateTime.UtcNow);
            winner.AddBookmark(BookmarkId.New(), VerseReference.Create(1, 1), DateTime.UtcNow);
            _unitOfWork.NextSaveException = new ConflictException("study.collection_conflict", "race");
            _unitOfWork.OnDiscard = () =>
            {
                _collections.Items.Clear();
                _collections.Items.Add(winner);
            };

            var result = await BookmarkAsync(User);

            Assert.False(result.Created);
            Assert.Equal(winner.Id.Value, result.Bookmark.CollectionId);
        }

        [Fact]
        public async Task The_number_of_collections_is_limited()
        {
            for (var i = 0; i < PersonalStudyLimits.Collections; i++)
                await CreateCollectionAsync(User, "c" + i);

            var error = await Assert.ThrowsAsync<ConflictException>(() => CreateCollectionAsync(User, "one more"));

            Assert.Equal("study.limit_reached", error.Code);
        }

        [Fact]
        public void Paging_follows_the_cursor_and_rejects_bad_values()
        {
            var first = Paging.Page(new[] { 1, 2, 3 }, 0, 2);
            Assert.Equal(new[] { 1, 2 }, first.Items);
            Assert.Equal((2, 2), Paging.Read(2, first.NextCursor));
            Assert.Null(Paging.Page(new[] { 3 }, 2, 2).NextCursor);

            Assert.Throws<ValidationException>(() => Paging.Read(0, null));
            Assert.Throws<ValidationException>(() => Paging.Read(Paging.MaxLimit + 1, null));
            Assert.Throws<ValidationException>(() => Paging.Read(null, "not a cursor"));
        }

        [Fact]
        public async Task A_missing_verse_is_not_found_and_nothing_is_saved()
        {
            var error = await Assert.ThrowsAsync<NotFoundException>(() => BookmarkAsync(User, verse: 2));

            Assert.Equal("quran.verse_not_found", error.Code);
            Assert.Empty(_collections.Items);
            Assert.Empty(_calls);
        }

        [Fact]
        public async Task Another_users_collection_and_bookmark_are_not_found()
        {
            var collection = await CreateCollectionAsync(User, "Mine");
            var bookmark = (await BookmarkAsync(User, collection.Id)).Bookmark;
            var other = await CreateCollectionAsync(Stranger, "Theirs");

            await Assert.ThrowsAsync<NotFoundException>(() => BookmarkAsync(Stranger, collection.Id));
            await Assert.ThrowsAsync<NotFoundException>(() => MoveAsync(Stranger, bookmark.Id, other.Id));
            await Assert.ThrowsAsync<NotFoundException>(() => MoveAsync(User, bookmark.Id, other.Id));
            await Assert.ThrowsAsync<NotFoundException>(() =>
                new Uc13RemoveBookmarkHandler(_collections, _unitOfWork)
                    .HandleAsync(new Uc13RemoveBookmarkCommand(Stranger, bookmark.Id), CancellationToken.None));
        }

        [Fact]
        public async Task A_bookmark_moves_keeping_its_id_and_can_then_be_removed()
        {
            var bookmark = (await BookmarkAsync(User)).Bookmark;
            var target = await CreateCollectionAsync(User, "Later");

            var moved = await MoveAsync(User, bookmark.Id, target.Id);

            Assert.Equal(bookmark.Id, moved.Id);
            Assert.Equal(target.Id, moved.CollectionId);
            await new Uc13RemoveBookmarkHandler(_collections, _unitOfWork)
                .HandleAsync(new Uc13RemoveBookmarkCommand(User, bookmark.Id), CancellationToken.None);
            Assert.All(_collections.Items, c => Assert.Empty(c.Bookmarks));
        }

        [Fact]
        public async Task A_deleted_note_and_another_users_note_are_not_found()
        {
            var note = await AddNoteAsync("first");

            await Assert.ThrowsAsync<NotFoundException>(() => UpdateNoteAsync(Stranger, note.Id, "x"));
            await Assert.ThrowsAsync<NotFoundException>(() => DeleteNoteAsync(Stranger, note.Id));

            Assert.Equal("second", (await UpdateNoteAsync(User, note.Id, "second")).Content);
            await DeleteNoteAsync(User, note.Id);

            await Assert.ThrowsAsync<NotFoundException>(() => UpdateNoteAsync(User, note.Id, "third"));
            await Assert.ThrowsAsync<NotFoundException>(() => DeleteNoteAsync(User, note.Id));
        }

        [Theory]
        [InlineData(-1, 3)]
        [InlineData(3, 3)]
        [InlineData(0, 10)]
        public async Task A_highlight_outside_the_verse_text_is_rejected(int start, int end)
        {
            var error = await Assert.ThrowsAsync<ValidationException>(() => HighlightAsync(start, end));

            Assert.Equal("study.highlight_range_invalid", error.Code);
            Assert.Empty(_highlights.Items);
        }

        [Theory]
        [InlineData("red")]
        [InlineData("1")]
        public async Task A_colour_must_be_one_of_the_names(string color)
        {
            var error = await Assert.ThrowsAsync<ValidationException>(() => HighlightAsync(0, 3, color));

            Assert.Equal("study.invalid_color", error.Code);
        }

        [Fact]
        public async Task A_highlight_can_cover_the_whole_verse_change_colour_and_be_removed_by_its_owner_only()
        {
            var highlight = await HighlightAsync(0, 9);
            var change = new Uc19ChangeHighlightColorHandler(_highlights, _unitOfWork);
            var remove = new Uc19RemoveHighlightHandler(_highlights, _unitOfWork);

            await Assert.ThrowsAsync<NotFoundException>(() => change.HandleAsync(
                new Uc19ChangeHighlightColorCommand(Stranger, highlight.Id, "Blue"), CancellationToken.None));
            await Assert.ThrowsAsync<NotFoundException>(() => remove.HandleAsync(
                new Uc19RemoveHighlightCommand(Stranger, highlight.Id), CancellationToken.None));

            var changed = await change.HandleAsync(
                new Uc19ChangeHighlightColorCommand(User, highlight.Id, "Blue"), CancellationToken.None);
            Assert.Equal("Blue", changed.Color.ToString());

            await remove.HandleAsync(new Uc19RemoveHighlightCommand(User, highlight.Id), CancellationToken.None);
            Assert.Empty(_highlights.Items);
        }
    }
}
