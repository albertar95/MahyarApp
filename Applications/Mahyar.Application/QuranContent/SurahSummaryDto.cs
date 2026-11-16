namespace Mahyar.Application.QuranContent
{
    /// <summary>One Surah in the Surah list (UC-05).</summary>
    public sealed record SurahSummaryDto(
        int Number,
        string ArabicName,
        string TransliteratedName,
        string EnglishMeaning,
        string RevelationType,
        int? OrderOfRevelation,
        int NumberOfVerses);
}
