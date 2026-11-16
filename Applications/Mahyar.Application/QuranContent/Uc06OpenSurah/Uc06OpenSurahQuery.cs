namespace Mahyar.Application.QuranContent.Uc06OpenSurah
{
    /// <summary>UC-06 Open Surah query. SurahNumber is validated by the Domain (1 - 114).</summary>
    public sealed record Uc06OpenSurahQuery(int SurahNumber);
}
