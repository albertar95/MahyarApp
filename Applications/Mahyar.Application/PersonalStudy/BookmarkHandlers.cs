using Mahyar.Application.Common;
using Mahyar.Application.QuranContent;
using Mahyar.Domain.PersonalStudy;
using Mahyar.Domain.SharedKernel;

namespace Mahyar.Application.PersonalStudy
{
    internal static class PersonalStudyRules
    {
        /// <summary>The verse reference, after checking that the verse exists.</summary>
        public static async Task<(VerseReference Reference, string ArabicText)> RequireVerseAsync(
            IQuranReadQueries quran, int surah, int verse, CancellationToken cancellationToken)
        {
            var reference = VerseReference.Create(surah, verse);
            var detail = await quran.GetVerseAsync(reference, cancellationToken)
                ?? throw new NotFoundException("quran.verse_not_found", "The verse was not found.");

            return (reference, detail.Verse.ArabicText);
        }

        // Another user's collection answers like a missing one, so ids reveal nothing.
        public static async Task<Collection> RequireCollectionAsync(
            ICollectionRepository collections, UserId userId, Guid id, CancellationToken cancellationToken)
        {
            var collection = await collections.GetByIdAsync(CollectionId.From(id), cancellationToken);
            if (collection is null || collection.UserId != userId)
                throw new NotFoundException("study.collection_not_found", "The collection was not found.");

            return collection;
        }

        public static async Task<Collection> RequireCollectionOfBookmarkAsync(
            ICollectionRepository collections, UserId userId, BookmarkId bookmarkId, CancellationToken cancellationToken)
        {
            return await collections.FindByBookmarkAsync(userId, bookmarkId, cancellationToken)
                ?? throw new NotFoundException("study.bookmark_not_found", "The bookmark was not found.");
        }
    }

    public sealed record Uc14CreateCollectionCommand(Guid UserId, string Name);

    /// <summary>UC-14 Create Collection.</summary>
    public sealed class Uc14CreateCollectionHandler : ICommandHandler<Uc14CreateCollectionCommand, CollectionDto>
    {
        private readonly ICollectionRepository _collections;
        private readonly IUnitOfWork _unitOfWork;
        private readonly TimeProvider _timeProvider;

        public Uc14CreateCollectionHandler(ICollectionRepository collections, IUnitOfWork unitOfWork, TimeProvider timeProvider)
        {
            _collections = collections;
            _unitOfWork = unitOfWork;
            _timeProvider = timeProvider;
        }

        public async Task<CollectionDto> HandleAsync(Uc14CreateCollectionCommand command, CancellationToken cancellationToken)
        {
            var owner = UserId.From(command.UserId);
            PersonalStudyLimits.Ensure(
                await _collections.CountAsync(owner, cancellationToken), PersonalStudyLimits.Collections);

            var collection = Collection.Create(
                CollectionId.New(),
                owner,
                CollectionName.Create(command.Name),
                _timeProvider.GetUtcNow().UtcDateTime);

            _collections.Add(collection);
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            return new CollectionDto(collection.Id.Value, collection.Name.Value, false, collection.CreatedAtUtc, 0);
        }
    }

    public sealed record Uc12BookmarkVerseCommand(Guid UserId, int Surah, int Verse, Guid? CollectionId);

    /// <summary>Created is false when the verse was already bookmarked in that collection.</summary>
    public sealed record Uc12BookmarkVerseResult(BookmarkDto Bookmark, bool Created);

    /// <summary>
    /// UC-12 Bookmark Verse. Without a collection the default one is used, and created on first use.
    /// Bookmarking the same verse again returns the existing bookmark.
    /// </summary>
    public sealed class Uc12BookmarkVerseHandler : ICommandHandler<Uc12BookmarkVerseCommand, Uc12BookmarkVerseResult>
    {
        private readonly ICollectionRepository _collections;
        private readonly IQuranReadQueries _quran;
        private readonly IUnitOfWork _unitOfWork;
        private readonly TimeProvider _timeProvider;

        public Uc12BookmarkVerseHandler(
            ICollectionRepository collections, IQuranReadQueries quran, IUnitOfWork unitOfWork, TimeProvider timeProvider)
        {
            _collections = collections;
            _quran = quran;
            _unitOfWork = unitOfWork;
            _timeProvider = timeProvider;
        }

        public async Task<Uc12BookmarkVerseResult> HandleAsync(Uc12BookmarkVerseCommand command, CancellationToken cancellationToken)
        {
            try
            {
                return await BookmarkAsync(command, cancellationToken);
            }
            catch (ConflictException conflict)
                when (conflict.Code is "study.already_bookmarked" or "study.collection_conflict")
            {
                // a concurrent request saved first: read again and answer as for a repeat
                _unitOfWork.DiscardChanges();
                return await BookmarkAsync(command, cancellationToken);
            }
        }

        private async Task<Uc12BookmarkVerseResult> BookmarkAsync(Uc12BookmarkVerseCommand command, CancellationToken cancellationToken)
        {
            var userId = UserId.From(command.UserId);
            var (reference, _) = await PersonalStudyRules.RequireVerseAsync(_quran, command.Surah, command.Verse, cancellationToken);
            var now = _timeProvider.GetUtcNow().UtcDateTime;

            Collection collection;
            if (command.CollectionId is { } id)
            {
                collection = await PersonalStudyRules.RequireCollectionAsync(_collections, userId, id, cancellationToken);
            }
            else
            {
                var existingDefault = await _collections.GetDefaultAsync(userId, cancellationToken);
                collection = existingDefault ?? Collection.CreateDefault(CollectionId.New(), userId, now);
                if (existingDefault is null)
                    _collections.Add(collection);
            }

            var existing = collection.Bookmarks.FirstOrDefault(b => b.Verse.Equals(reference));
            if (existing is not null)
                return new Uc12BookmarkVerseResult(BookmarkDto.From(collection, existing), false);

            var bookmarkId = BookmarkId.New();
            collection.AddBookmark(bookmarkId, reference, now);
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            var bookmark = collection.Bookmarks.First(b => b.Id == bookmarkId);

            return new Uc12BookmarkVerseResult(BookmarkDto.From(collection, bookmark), true);
        }
    }

    public sealed record Uc13RemoveBookmarkCommand(Guid UserId, Guid BookmarkId);

    /// <summary>UC-13 Remove Bookmark.</summary>
    public sealed class Uc13RemoveBookmarkHandler : ICommandHandler<Uc13RemoveBookmarkCommand, bool>
    {
        private readonly ICollectionRepository _collections;
        private readonly IUnitOfWork _unitOfWork;

        public Uc13RemoveBookmarkHandler(ICollectionRepository collections, IUnitOfWork unitOfWork)
        {
            _collections = collections;
            _unitOfWork = unitOfWork;
        }

        public async Task<bool> HandleAsync(Uc13RemoveBookmarkCommand command, CancellationToken cancellationToken)
        {
            var bookmarkId = BookmarkId.From(command.BookmarkId);
            var collection = await PersonalStudyRules.RequireCollectionOfBookmarkAsync(
                _collections, UserId.From(command.UserId), bookmarkId, cancellationToken);

            collection.RemoveBookmark(bookmarkId);
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            return true;
        }
    }

    public sealed record Uc15MoveBookmarkCommand(Guid UserId, Guid BookmarkId, Guid TargetCollectionId);

    /// <summary>UC-15 Move Bookmark. Moving it to the collection it is in changes nothing.</summary>
    public sealed class Uc15MoveBookmarkHandler : ICommandHandler<Uc15MoveBookmarkCommand, BookmarkDto>
    {
        private readonly ICollectionRepository _collections;
        private readonly IUnitOfWork _unitOfWork;

        public Uc15MoveBookmarkHandler(ICollectionRepository collections, IUnitOfWork unitOfWork)
        {
            _collections = collections;
            _unitOfWork = unitOfWork;
        }

        public async Task<BookmarkDto> HandleAsync(Uc15MoveBookmarkCommand command, CancellationToken cancellationToken)
        {
            var userId = UserId.From(command.UserId);
            var bookmarkId = BookmarkId.From(command.BookmarkId);
            var source = await PersonalStudyRules.RequireCollectionOfBookmarkAsync(_collections, userId, bookmarkId, cancellationToken);
            var target = await PersonalStudyRules.RequireCollectionAsync(
                _collections, userId, command.TargetCollectionId, cancellationToken);

            var bookmark = source.Bookmarks.First(b => b.Id == bookmarkId);
            if (source.Id != target.Id)
            {
                if (target.Bookmarks.Any(b => b.Verse.Equals(bookmark.Verse)))
                    throw new ConflictException("study.already_bookmarked", "The verse is already bookmarked there.");

                source.MoveBookmarkTo(bookmarkId, target);
                await _unitOfWork.SaveChangesAsync(cancellationToken);
            }

            return BookmarkDto.From(target, bookmark);
        }
    }
}
