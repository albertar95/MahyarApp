using Mahyar.Domain.Common;
using Mahyar.Domain.SharedKernel;

namespace Mahyar.Domain.PersonalStudy.Events
{
    // UC-14 Create Collection (also raised for the default collection, UC-12)
    public sealed record CollectionCreated(CollectionId CollectionId, UserId UserId) : DomainEvent;

    // UC-12 Bookmark Verse
    public sealed record VerseBookmarked(CollectionId CollectionId, BookmarkId BookmarkId, VerseReference Verse) : DomainEvent;

    // UC-13 Remove Bookmark
    public sealed record BookmarkRemoved(CollectionId CollectionId, BookmarkId BookmarkId) : DomainEvent;

    // UC-15 Move Bookmark. Raised on the source collection only.
    public sealed record BookmarkMoved(BookmarkId BookmarkId, CollectionId FromCollectionId, CollectionId ToCollectionId) : DomainEvent;

    // UC-16 Add Note to Verse
    public sealed record NoteCreated(NoteId NoteId, UserId UserId, VerseReference Verse) : DomainEvent;

    // UC-17 Update Note
    public sealed record NoteUpdated(NoteId NoteId) : DomainEvent;

    // UC-18 Delete Note
    public sealed record NoteDeleted(NoteId NoteId) : DomainEvent;

    // UC-19 Highlight Verse
    public sealed record VerseHighlighted(HighlightId HighlightId, UserId UserId, VerseReference Verse) : DomainEvent;

    // UC-19 Change highlight colour
    public sealed record HighlightUpdated(HighlightId HighlightId) : DomainEvent;
}
