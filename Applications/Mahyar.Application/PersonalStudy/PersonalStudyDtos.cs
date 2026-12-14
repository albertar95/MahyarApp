using Mahyar.Domain.PersonalStudy;

namespace Mahyar.Application.PersonalStudy
{
    /// <summary>Lists are wrapped, so that paging fields can be added later without breaking API v1.</summary>
    public sealed record ItemList<T>(IReadOnlyList<T> Items);

    public sealed record CollectionDto(Guid Id, string Name, bool IsDefault, DateTime CreatedAtUtc, int BookmarkCount);

    public sealed record BookmarkDto(Guid Id, Guid CollectionId, int Surah, int Verse, DateTime CreatedAtUtc)
    {
        public static BookmarkDto From(Collection collection, Bookmark bookmark) =>
            new(bookmark.Id.Value, collection.Id.Value, bookmark.Verse.Surah.Value, bookmark.Verse.Verse.Value, bookmark.CreatedAtUtc);
    }

    public sealed record NoteDto(Guid Id, int Surah, int Verse, string Content, DateTime CreatedAtUtc, DateTime? UpdatedAtUtc)
    {
        public static NoteDto From(Note note) =>
            new(note.Id.Value, note.Verse.Surah.Value, note.Verse.Verse.Value, note.Content.Value, note.CreatedAtUtc, note.UpdatedAtUtc);
    }

    /// <summary>
    /// Offsets are UTF-16 code unit positions in the verse's Arabic text; the end is exclusive.
    /// </summary>
    public sealed record HighlightDto(
        Guid Id, int Surah, int Verse, int StartOffset, int EndOffset, HighlightColor Color, DateTime CreatedAtUtc)
    {
        public static HighlightDto From(Highlight highlight) =>
            new(highlight.Id.Value, highlight.Verse.Surah.Value, highlight.Verse.Verse.Value,
                highlight.StartOffset, highlight.EndOffset, highlight.Color, highlight.CreatedAtUtc);
    }
}
