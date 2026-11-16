namespace Mahyar.Application.QuranContent
{
    /// <summary>One verse with its structural metadata (UC-06, UC-07).</summary>
    public sealed record VerseDto(int Surah, int Verse, string ArabicText, int Juz, int Hizb, int Page, int Ruku);
}
