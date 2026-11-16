using System;
using Mahyar.Domain.SharedKernel;

namespace Mahyar.Domain.QuranContent.Services
{
    /// <summary>
    /// UC-48 Import Quran content: builds a complete new Surah from import data.
    ///
    /// Stateless. It only creates new Surah objects; it never receives or modifies an
    /// existing Surah. Corrections to canonical text stay in the internal UC-52 path
    /// (owner decision D21).
    /// </summary>
    public sealed class QuranImportService
    {
        /// <summary>UC-48: creates a new Surah with all of its verses, numbered 1..N in order.</summary>
        public Surah CreateSurah(SurahImportData data)
        {
            if (data.Verses.Count == 0)
                throw new ArgumentException("A surah must have at least one verse.", nameof(data));

            for (var index = 0; index < data.Verses.Count; index++)
            {
                if (data.Verses[index].VerseNumber != index + 1)
                    throw new ArgumentException("Verse numbers must be contiguous and start at 1.", nameof(data));
            }

            // Names, surah number and revelation are validated by the existing Domain factories.
            var surah = Surah.Create(
                SurahNumber.Create(data.Number),
                data.ArabicName,
                data.TransliteratedName,
                data.EnglishMeaning,
                RevelationInfo.Create(data.RevelationType, data.OrderOfRevelation));

            foreach (var verse in data.Verses)
            {
                surah.AddVerse(
                    verse.ArabicText,
                    JuzNumber.Create(verse.Juz),
                    HizbNumber.Create(verse.Hizb),
                    PageNumber.Create(verse.Page),
                    RukuNumber.Create(verse.Ruku));
            }

            return surah;
        }
    }
}
