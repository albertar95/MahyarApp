using Mahyar.Domain.QuranContent;

namespace Mahyar.Application.Translations
{
    /// <summary>
    /// A published translation with what its licence asks to show to readers (name, publisher, source, version).
    /// </summary>
    public sealed record TranslationInfoDto(
        Guid Id, string Language, string Name, string Publisher, string SourceName, string SourceUrl, string Version)
    {
        public static TranslationInfoDto From(Translation translation) =>
            new(translation.Id.Value, translation.Language.Code, translation.Name, translation.Publisher,
                translation.SourceName, translation.SourceUrl, translation.Version);
    }

    /// <summary>A translation with its place in the review process (administrators only).</summary>
    public sealed record TranslationAdminDto(
        Guid Id, string Language, string Name, string Publisher, string SourceName, string SourceUrl, string Version,
        TranslationStatus Status, Guid SubmittedBy, DateTime SubmittedAtUtc,
        Guid? ReviewedBy, DateTime? ReviewedAtUtc, string? ReviewNotes, DateTime? PublishedAtUtc)
    {
        public static TranslationAdminDto From(Translation t) =>
            new(t.Id.Value, t.Language.Code, t.Name, t.Publisher, t.SourceName, t.SourceUrl, t.Version,
                t.Status, t.SubmittedBy.Value, t.SubmittedAtUtc,
                t.ReviewedBy?.Value, t.ReviewedAtUtc, t.ReviewNotes, t.PublishedAtUtc);
    }

    public sealed record TranslationList<T>(IReadOnlyList<T> Items);

    /// <summary>The text of one verse in a translation. Footnotes are part of the licensed content.</summary>
    public sealed record TranslationTextDto(int Surah, int Verse, string Text, string? Footnotes);

    public sealed record TranslationVerseResult(TranslationInfoDto Translation, TranslationTextDto Verse);

    public sealed record TranslationSurahResult(TranslationInfoDto Translation, int Surah, IReadOnlyList<TranslationTextDto> Verses);
}
