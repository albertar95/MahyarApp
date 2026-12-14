using Mahyar.Domain.PersonalStudy;
using Mahyar.Domain.SharedKernel;

namespace Mahyar.Application.PersonalStudy
{
    /// <summary>Repository for the Collection aggregate; collections are loaded with their bookmarks.</summary>
    public interface ICollectionRepository
    {
        Task<Collection?> GetByIdAsync(CollectionId id, CancellationToken cancellationToken);

        Task<Collection?> GetDefaultAsync(UserId userId, CancellationToken cancellationToken);

        /// <summary>The user's collection that holds this bookmark, or null (also for another user's bookmark).</summary>
        Task<Collection?> FindByBookmarkAsync(UserId userId, BookmarkId bookmarkId, CancellationToken cancellationToken);

        Task<int> CountAsync(UserId userId, CancellationToken cancellationToken);

        void Add(Collection collection);
    }

    public interface INoteRepository
    {
        Task<Note?> GetByIdAsync(NoteId id, CancellationToken cancellationToken);

        /// <summary>All stored notes of the user, deleted ones included.</summary>
        Task<int> CountAsync(UserId userId, CancellationToken cancellationToken);

        void Add(Note note);
    }

    public interface IHighlightRepository
    {
        Task<Highlight?> GetByIdAsync(HighlightId id, CancellationToken cancellationToken);

        Task<int> CountAsync(UserId userId, CancellationToken cancellationToken);

        void Add(Highlight highlight);

        void Remove(Highlight highlight);
    }

    /// <summary>Read side of Personal Study (ADR-004 point 4). Every method is limited to one user.</summary>
    public interface IPersonalStudyQueries
    {
        Task<IReadOnlyList<CollectionDto>> ListCollectionsAsync(UserId userId, CancellationToken cancellationToken);

        /// <summary>Null when the user has no collection with this id.</summary>
        Task<IReadOnlyList<BookmarkDto>?> ListBookmarksAsync(
            UserId userId, CollectionId collectionId, int skip, int take, CancellationToken cancellationToken);

        /// <summary>Notes that are not deleted, optionally of one surah or verse.</summary>
        Task<IReadOnlyList<NoteDto>> ListNotesAsync(
            UserId userId, int? surah, int? verse, int skip, int take, CancellationToken cancellationToken);

        Task<IReadOnlyList<HighlightDto>> ListHighlightsAsync(
            UserId userId, int? surah, int? verse, int skip, int take, CancellationToken cancellationToken);
    }
}
