using System.Collections.Generic;

namespace Mahyar.Application.QuranContent
{
    /// <summary>A verse with its Surah names and translations (UC-07).</summary>
    public sealed record VerseDetailDto(
        VerseDto Verse,
        string SurahArabicName,
        string SurahTransliteratedName,
        IReadOnlyList<TranslationDto> Translations);
}
