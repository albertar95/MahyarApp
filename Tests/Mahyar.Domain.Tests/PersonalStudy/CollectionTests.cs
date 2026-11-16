using System;
using Mahyar.Domain.PersonalStudy;
using Mahyar.Domain.PersonalStudy.Events;
using Mahyar.Domain.SharedKernel;
using Xunit;

namespace Mahyar.Domain.Tests.PersonalStudy
{
    public class CollectionTests
    {
        private static readonly DateTime CreatedAt = new(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);

        private static Collection NewCollection(UserId userId) =>
            Collection.Create(CollectionId.New(), userId, CollectionName.Create("Favourites"), CreatedAt);

        [Fact]
        public void Create_RaisesCollectionCreated_AndIsNotDefault()
        {
            var collectionId = CollectionId.New();
            var userId = UserId.New();

            var collection = Collection.Create(collectionId, userId, CollectionName.Create("Favourites"), CreatedAt);

            var evt = Assert.IsType<CollectionCreated>(Assert.Single(collection.DomainEvents));
            Assert.Equal(collectionId, evt.CollectionId);
            Assert.Equal(userId, evt.UserId);
            Assert.Equal("Favourites", collection.Name.Value);
            Assert.False(collection.IsDefault);
        }

        [Fact]
        public void CreateDefault_NameIsBookmarks_IsDefault_AndRaisesCollectionCreated()
        {
            var collectionId = CollectionId.New();
            var userId = UserId.New();

            var collection = Collection.CreateDefault(collectionId, userId, CreatedAt);

            Assert.Equal("Bookmarks", collection.Name.Value);
            Assert.True(collection.IsDefault);
            var evt = Assert.IsType<CollectionCreated>(Assert.Single(collection.DomainEvents));
            Assert.Equal(collectionId, evt.CollectionId);
            Assert.Equal(userId, evt.UserId);
        }

        [Fact]
        public void CollectionName_Create_TrimsValue()
        {
            Assert.Equal("Study", CollectionName.Create("  Study  ").Value);
        }

        [Fact]
        public void CollectionName_Create_EmptyOrTooLong_Throws()
        {
            Assert.Throws<ArgumentException>(() => CollectionName.Create("   "));
            Assert.Throws<ArgumentException>(() => CollectionName.Create(new string('a', 101)));
        }

        [Fact]
        public void AddBookmark_AddsBookmarkAndRaisesVerseBookmarked()
        {
            var collection = NewCollection(UserId.New());
            collection.ClearDomainEvents();
            var bookmarkId = BookmarkId.New();
            var verse = VerseReference.Create(1, 1);

            collection.AddBookmark(bookmarkId, verse, CreatedAt);

            var bookmark = Assert.Single(collection.Bookmarks);
            Assert.Equal(bookmarkId, bookmark.Id);
            Assert.Equal(verse, bookmark.Verse);
            Assert.Equal(CreatedAt, bookmark.CreatedAtUtc);
            var evt = Assert.IsType<VerseBookmarked>(Assert.Single(collection.DomainEvents));
            Assert.Equal(collection.Id, evt.CollectionId);
            Assert.Equal(bookmarkId, evt.BookmarkId);
            Assert.Equal(verse, evt.Verse);
        }

        [Fact]
        public void AddBookmark_SameVerseTwiceInCollection_Throws()
        {
            var collection = NewCollection(UserId.New());
            var verse = VerseReference.Create(2, 5);
            collection.AddBookmark(BookmarkId.New(), verse, CreatedAt);

            var ex = Assert.Throws<InvalidOperationException>(() =>
                collection.AddBookmark(BookmarkId.New(), verse, CreatedAt));

            Assert.Equal("This verse is already bookmarked in this collection.", ex.Message);
            Assert.Single(collection.Bookmarks);
        }

        [Fact]
        public void RemoveBookmark_RemovesBookmarkAndRaisesBookmarkRemoved()
        {
            var collection = NewCollection(UserId.New());
            var bookmarkId = BookmarkId.New();
            collection.AddBookmark(bookmarkId, VerseReference.Create(1, 1), CreatedAt);
            collection.ClearDomainEvents();

            collection.RemoveBookmark(bookmarkId);

            Assert.Empty(collection.Bookmarks);
            var evt = Assert.IsType<BookmarkRemoved>(Assert.Single(collection.DomainEvents));
            Assert.Equal(collection.Id, evt.CollectionId);
            Assert.Equal(bookmarkId, evt.BookmarkId);
        }

        [Fact]
        public void RemoveBookmark_UnknownBookmark_Throws()
        {
            var collection = NewCollection(UserId.New());

            var ex = Assert.Throws<InvalidOperationException>(() =>
                collection.RemoveBookmark(BookmarkId.New()));

            Assert.Equal("The bookmark was not found in this collection.", ex.Message);
        }

        [Fact]
        public void MoveBookmarkTo_MovesBookmark_AndRaisesBookmarkMovedOnSourceOnly()
        {
            var userId = UserId.New();
            var source = NewCollection(userId);
            var target = Collection.Create(CollectionId.New(), userId, CollectionName.Create("Later"), CreatedAt);
            var bookmarkId = BookmarkId.New();
            var verse = VerseReference.Create(1, 1);
            source.AddBookmark(bookmarkId, verse, CreatedAt);
            source.ClearDomainEvents();
            target.ClearDomainEvents();

            source.MoveBookmarkTo(bookmarkId, target);

            Assert.Empty(source.Bookmarks);
            var moved = Assert.Single(target.Bookmarks);
            Assert.Equal(bookmarkId, moved.Id);
            Assert.Equal(verse, moved.Verse);
            Assert.Equal(CreatedAt, moved.CreatedAtUtc);
            var evt = Assert.IsType<BookmarkMoved>(Assert.Single(source.DomainEvents));
            Assert.Equal(bookmarkId, evt.BookmarkId);
            Assert.Equal(source.Id, evt.FromCollectionId);
            Assert.Equal(target.Id, evt.ToCollectionId);
            Assert.Empty(target.DomainEvents);
        }

        [Fact]
        public void MoveBookmarkTo_DifferentUser_Throws()
        {
            var source = NewCollection(UserId.New());
            var target = NewCollection(UserId.New());
            var bookmarkId = BookmarkId.New();
            source.AddBookmark(bookmarkId, VerseReference.Create(1, 1), CreatedAt);

            var ex = Assert.Throws<InvalidOperationException>(() => source.MoveBookmarkTo(bookmarkId, target));

            Assert.Equal("Bookmarks can only be moved between the same user's collections.", ex.Message);
            Assert.Single(source.Bookmarks);
            Assert.Empty(target.Bookmarks);
        }

        [Fact]
        public void MoveBookmarkTo_TargetAlreadyHasVerse_ThrowsAndNothingChanges()
        {
            var userId = UserId.New();
            var source = NewCollection(userId);
            var target = Collection.Create(CollectionId.New(), userId, CollectionName.Create("Later"), CreatedAt);
            var verse = VerseReference.Create(1, 1);
            var bookmarkId = BookmarkId.New();
            source.AddBookmark(bookmarkId, verse, CreatedAt);
            target.AddBookmark(BookmarkId.New(), verse, CreatedAt);
            source.ClearDomainEvents();

            var ex = Assert.Throws<InvalidOperationException>(() => source.MoveBookmarkTo(bookmarkId, target));

            Assert.Equal("This verse is already bookmarked in this collection.", ex.Message);
            Assert.Single(source.Bookmarks);
            Assert.Single(target.Bookmarks);
            Assert.Empty(source.DomainEvents);
        }
    }
}
