using Mahyar.Domain.QuranContent;

namespace Mahyar.Application.Tafsirs
{
    /// <summary>
    /// A published tafsir with what its licence asks to show to readers (name, author, source, version).
    /// </summary>
    public sealed record TafsirInfoDto(
        Guid Id, string Language, string Name, string Author, string SourceName, string SourceUrl, string Version)
    {
        public static TafsirInfoDto From(Tafsir tafsir) =>
            new(tafsir.Id.Value, tafsir.Language.Code, tafsir.Name, tafsir.Author,
                tafsir.SourceName, tafsir.SourceUrl, tafsir.Version);
    }

    /// <summary>A tafsir with its place in the review process (administrators only).</summary>
    public sealed record TafsirAdminDto(
        Guid Id, string Language, string Name, string Author, string SourceName, string SourceUrl, string Version,
        TafsirStatus Status, Guid SubmittedBy, DateTime SubmittedAtUtc,
        Guid? ReviewedBy, DateTime? ReviewedAtUtc, string? ReviewNotes, DateTime? PublishedAtUtc)
    {
        public static TafsirAdminDto From(Tafsir t) =>
            new(t.Id.Value, t.Language.Code, t.Name, t.Author, t.SourceName, t.SourceUrl, t.Version,
                t.Status, t.SubmittedBy.Value, t.SubmittedAtUtc,
                t.ReviewedBy?.Value, t.ReviewedAtUtc, t.ReviewNotes, t.PublishedAtUtc);
    }

    public sealed record TafsirList<T>(IReadOnlyList<T> Items);

    /// <summary>The tafsir of one verse.</summary>
    public sealed record TafsirTextDto(int Surah, int Verse, string Text);

    public sealed record TafsirVerseResult(TafsirInfoDto Tafsir, TafsirTextDto Verse);

    public sealed record TafsirSurahResult(TafsirInfoDto Tafsir, int Surah, IReadOnlyList<TafsirTextDto> Verses);
}
