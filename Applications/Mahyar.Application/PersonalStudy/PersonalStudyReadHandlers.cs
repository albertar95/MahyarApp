using Mahyar.Application.Common;
using Mahyar.Domain.SharedKernel;

namespace Mahyar.Application.PersonalStudy
{
    public sealed record ListCollectionsQuery(Guid UserId);

    public sealed record ListBookmarksQuery(Guid UserId, Guid CollectionId);

    public sealed record ListNotesQuery(Guid UserId, int? Surah, int? Verse);

    public sealed record ListHighlightsQuery(Guid UserId, int? Surah, int? Verse);

    /// <summary>The reads of the caller's own study data (UC-12 to UC-19).</summary>
    public sealed class PersonalStudyReadHandlers :
        IQueryHandler<ListCollectionsQuery, ItemList<CollectionDto>>,
        IQueryHandler<ListBookmarksQuery, ItemList<BookmarkDto>>,
        IQueryHandler<ListNotesQuery, ItemList<NoteDto>>,
        IQueryHandler<ListHighlightsQuery, ItemList<HighlightDto>>
    {
        private readonly IPersonalStudyQueries _queries;

        public PersonalStudyReadHandlers(IPersonalStudyQueries queries)
        {
            _queries = queries;
        }

        public async Task<ItemList<CollectionDto>> HandleAsync(ListCollectionsQuery query, CancellationToken cancellationToken) =>
            new(await _queries.ListCollectionsAsync(UserId.From(query.UserId), cancellationToken));

        public async Task<ItemList<BookmarkDto>> HandleAsync(ListBookmarksQuery query, CancellationToken cancellationToken)
        {
            var bookmarks = await _queries.ListBookmarksAsync(
                UserId.From(query.UserId), CollectionId.From(query.CollectionId), cancellationToken)
                ?? throw new NotFoundException("study.collection_not_found", "The collection was not found.");

            return new(bookmarks);
        }

        public async Task<ItemList<NoteDto>> HandleAsync(ListNotesQuery query, CancellationToken cancellationToken)
        {
            EnsureFilter(query.Surah, query.Verse);

            return new(await _queries.ListNotesAsync(UserId.From(query.UserId), query.Surah, query.Verse, cancellationToken));
        }

        public async Task<ItemList<HighlightDto>> HandleAsync(ListHighlightsQuery query, CancellationToken cancellationToken)
        {
            EnsureFilter(query.Surah, query.Verse);

            return new(await _queries.ListHighlightsAsync(UserId.From(query.UserId), query.Surah, query.Verse, cancellationToken));
        }

        private static void EnsureFilter(int? surah, int? verse)
        {
            if (verse is not null && surah is null)
                throw new ValidationException("study.surah_required", "A verse filter needs a surah.");

            // invalid numbers are rejected by the Domain
            if (surah is { } s)
                _ = VerseReference.Create(s, verse ?? 1);
        }
    }
}
