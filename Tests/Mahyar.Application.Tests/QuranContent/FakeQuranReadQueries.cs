using Mahyar.Application.QuranContent;
using Mahyar.Domain.SharedKernel;

namespace Mahyar.Application.Tests.QuranContent
{
    /// <summary>In-memory IQuranReadQueries. Returns the configured data and counts the calls.</summary>
    public sealed class FakeQuranReadQueries : IQuranReadQueries
    {
        /// <summary>Value returned by ListSurahsAsync.</summary>
        public IReadOnlyList<SurahSummaryDto> Surahs { get; set; } = Array.Empty<SurahSummaryDto>();

        /// <summary>Returned by GetSurahAsync only when its number matches the requested number.</summary>
        public SurahDetailDto? Surah { get; set; }

        /// <summary>Returned by GetVerseAsync only when its surah and verse match the requested reference.</summary>
        public VerseDetailDto? Verse { get; set; }

        public int ListCalls { get; private set; }

        public int GetSurahCalls { get; private set; }

        public int GetVerseCalls { get; private set; }

        public SurahNumber? LastSurahNumber { get; private set; }

        public VerseReference? LastVerseReference { get; private set; }

        public Task<IReadOnlyList<SurahSummaryDto>> ListSurahsAsync(CancellationToken cancellationToken)
        {
            ListCalls++;
            return Task.FromResult(Surahs);
        }

        public Task<SurahDetailDto?> GetSurahAsync(SurahNumber number, CancellationToken cancellationToken)
        {
            GetSurahCalls++;
            LastSurahNumber = number;

            SurahDetailDto? result = Surah is not null && Surah.Surah.Number == number.Value ? Surah : null;
            return Task.FromResult(result);
        }

        public Task<VerseDetailDto?> GetVerseAsync(VerseReference reference, CancellationToken cancellationToken)
        {
            GetVerseCalls++;
            LastVerseReference = reference;

            VerseDetailDto? result = Verse is not null
                && Verse.Verse.Surah == reference.Surah.Value
                && Verse.Verse.Verse == reference.Verse.Value
                ? Verse
                : null;
            return Task.FromResult(result);
        }

        public static SurahSummaryDto CreateSurahSummary(int number, int numberOfVerses) =>
            new(number, $"Surah {number} (Arabic)", $"Surah {number}", $"Meaning {number}", "Meccan", number, numberOfVerses);

        public static VerseDto CreateVerse(int surah, int verse) =>
            new(surah, verse, $"Verse {surah}:{verse}", 1, 1, 1, 1);

        public static SurahDetailDto CreateSurahDetail(int number, int numberOfVerses)
        {
            var verses = Enumerable.Range(1, numberOfVerses).Select(v => CreateVerse(number, v)).ToList();
            return new SurahDetailDto(CreateSurahSummary(number, numberOfVerses), verses);
        }

        public static VerseDetailDto CreateVerseDetail(int surah, int verse) =>
            new(CreateVerse(surah, verse), $"Surah {surah} (Arabic)", $"Surah {surah}", new List<TranslationDto>());
    }
}
