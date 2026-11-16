using System.Collections.Generic;

namespace Mahyar.Domain.QuranContent.Services
{
    /// <summary>Complete data for one new Surah, as used by the UC-48 content import.</summary>
    public sealed record SurahImportData(
        int Number,
        string ArabicName,
        string TransliteratedName,
        string EnglishMeaning,
        RevelationType RevelationType,
        int? OrderOfRevelation,
        IReadOnlyList<VerseImportData> Verses);
}
