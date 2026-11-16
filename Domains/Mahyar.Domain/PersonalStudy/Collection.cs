using System;
using System.Collections.Generic;
using System.Linq;
using Mahyar.Domain.Common;
using Mahyar.Domain.PersonalStudy.Events;
using Mahyar.Domain.SharedKernel;

namespace Mahyar.Domain.PersonalStudy
{
    /// <summary>
    /// UC-12/UC-13/UC-14/UC-15 — a user's named collection of bookmarked verses.
    /// Owns its Bookmark entities. A verse can be bookmarked at most once per collection.
    /// </summary>
    public sealed class Collection : AggregateRoot<CollectionId>
    {
        public const string DefaultName = "Bookmarks";

        private readonly List<Bookmark> _bookmarks = [];

        public UserId UserId { get; private set; }
        public CollectionName Name { get; private set; }
        public bool IsDefault { get; private set; }
        public DateTime CreatedAtUtc { get; private set; }
        public IReadOnlyList<Bookmark> Bookmarks => _bookmarks.AsReadOnly();

        // EF Core materialisation only.
        private Collection()
            : base(default)
        {
            Name = null!;
        }

        private Collection(
            CollectionId id,
            UserId userId,
            CollectionName name,
            bool isDefault,
            DateTime createdAtUtc)
            : base(id)
        {
            UserId = userId;
            Name = name;
            IsDefault = isDefault;
            CreatedAtUtc = createdAtUtc;
        }

        /// <summary>UC-14 — Create Collection.</summary>
        public static Collection Create(
            CollectionId id,
            UserId userId,
            CollectionName name,
            DateTime createdAtUtc)
        {
            var collection = new Collection(id, userId, name, false, createdAtUtc);

            collection.RaiseDomainEvent(new CollectionCreated(id, userId));

            return collection;
        }

        /// <summary>
        /// UC-12 — the default "Bookmarks" collection. Bookmarks saved without a chosen
        /// collection go here.
        /// </summary>
        public static Collection CreateDefault(
            CollectionId id,
            UserId userId,
            DateTime createdAtUtc)
        {
            var name = CollectionName.Create(DefaultName);
            var collection = new Collection(id, userId, name, true, createdAtUtc);

            collection.RaiseDomainEvent(new CollectionCreated(id, userId));

            return collection;
        }

        /// <summary>UC-12 — Bookmark Verse. The same verse cannot be bookmarked twice in one collection.</summary>
        public void AddBookmark(BookmarkId bookmarkId, VerseReference verse, DateTime createdAtUtc)
        {
            EnsureNotBookmarked(verse);

            _bookmarks.Add(new Bookmark(bookmarkId, verse, createdAtUtc));

            RaiseDomainEvent(new VerseBookmarked(Id, bookmarkId, verse));
        }

        /// <summary>UC-13 — Remove Bookmark.</summary>
        public void RemoveBookmark(BookmarkId bookmarkId)
        {
            var bookmark = FindBookmark(bookmarkId);

            _bookmarks.Remove(bookmark);

            RaiseDomainEvent(new BookmarkRemoved(Id, bookmarkId));
        }

        /// <summary>
        /// UC-15 — Move Bookmark. The bookmark keeps its id, verse and creation time and
        /// joins the target collection. Only the source collection raises BookmarkMoved.
        /// </summary>
        public void MoveBookmarkTo(BookmarkId bookmarkId, Collection target)
        {
            var bookmark = FindBookmark(bookmarkId);

            if (target.UserId != UserId)
                throw new InvalidOperationException("Bookmarks can only be moved between the same user's collections.");

            target.EnsureNotBookmarked(bookmark.Verse);

            _bookmarks.Remove(bookmark);
            target._bookmarks.Add(bookmark);

            RaiseDomainEvent(new BookmarkMoved(bookmarkId, Id, target.Id));
        }

        private void EnsureNotBookmarked(VerseReference verse)
        {
            if (_bookmarks.Any(b => b.Verse.Equals(verse)))
                throw new InvalidOperationException("This verse is already bookmarked in this collection.");
        }

        private Bookmark FindBookmark(BookmarkId bookmarkId)
        {
            var bookmark = _bookmarks.Find(b => b.Id == bookmarkId);

            return bookmark ?? throw new InvalidOperationException("The bookmark was not found in this collection.");
        }
    }
}
