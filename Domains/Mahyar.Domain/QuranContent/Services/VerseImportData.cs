namespace Mahyar.Domain.QuranContent.Services
{
    /// <summary>One verse (ayah) of a Surah import (UC-48). Verse numbers must run 1..N in order.</summary>
    public sealed record VerseImportData(int VerseNumber, string ArabicText, int Juz, int Hizb, int Page, int Ruku);
}
