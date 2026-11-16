using System;
using System.Collections.Generic;
using System.Linq;
using Mahyar.Domain.Common;
using Mahyar.Domain.SharedKernel;

namespace Mahyar.Domain.QuranContent
{
    /// <summary>
    /// Aggregate root for a single Surah and its Verses.
    ///
    /// Deliberately NOT "Quran" as a whole: loading all 114 Surahs just to read one
    /// Verse would be wasteful, and each Surah already has a clear, stable identity
    /// (its canonical number) and internal consistency rules (verses must be
    /// contiguous, numbered from 1). See Documentations/03-Phase2/3.entities/Entities.txt.
    ///
    /// Canonical Quranic text is read-only for normal users; it is only ever created
    /// or corrected through the administrative content-import pipeline (UC-48, UC-52),
    /// which is why the mutating members are internal rather than public.
    /// </summary>
    public sealed class Surah : AggregateRoot<SurahNumber>
    {
        private readonly List<Verse> _verses = [];

        public string ArabicName { get; private set; }
        public string TransliteratedName { get; private set; }
        public string EnglishMeaning { get; private set; }
        public RevelationInfo Revelation { get; private set; }

        public IReadOnlyList<Verse> Verses => _verses.AsReadOnly();
        public int NumberOfVerses => _verses.Count;

        // EF Core materialisation only.
        private Surah()
            : base(default)
        {
            ArabicName = null!;
            TransliteratedName = null!;
            EnglishMeaning = null!;
            Revelation = null!;
        }

        private Surah(
            SurahNumber number,
            string arabicName,
            string transliteratedName,
            string englishMeaning,
            RevelationInfo revelation)
            : base(number)
        {
            ArabicName = arabicName;
            TransliteratedName = transliteratedName;
            EnglishMeaning = englishMeaning;
            Revelation = revelation;
        }

        public static Surah Create(
            SurahNumber number,
            string arabicName,
            string transliteratedName,
            string englishMeaning,
            RevelationInfo revelation)
        {
            if (string.IsNullOrWhiteSpace(arabicName))
                throw new ArgumentException("Arabic name is required.", nameof(arabicName));

            if (string.IsNullOrWhiteSpace(transliteratedName))
                throw new ArgumentException("Transliterated name is required.", nameof(transliteratedName));

            return new Surah(
                number,
                arabicName.Trim(),
                transliteratedName.Trim(),
                englishMeaning?.Trim() ?? string.Empty,
                revelation);
        }

        /// <summary>
        /// Appends the next Verse to this Surah during content import.
        /// Verses must be added in order (1, 2, 3, ...) so the aggregate can guarantee
        /// there are no gaps in the canonical text.
        /// </summary>
        internal void AddVerse(
            string arabicText,
            JuzNumber juz,
            HizbNumber hizb,
            PageNumber page,
            RukuNumber ruku)
        {
            var nextVerseNumber = VerseNumber.Create(_verses.Count + 1);
            var reference = VerseReference.Create(Id, nextVerseNumber);

            _verses.Add(Verse.Create(reference, arabicText, juz, hizb, page, ruku));
        }

        internal void CorrectVerseText(VerseNumber verseNumber, string arabicText)
        {
            var verse = GetVerse(verseNumber);
            verse.CorrectText(arabicText);
        }

        public Verse GetVerse(VerseNumber verseNumber)
        {
            var verse = _verses.FirstOrDefault(v => v.Id.Verse == verseNumber);

            if (verse is null)
                throw new InvalidOperationException(
                    $"Surah {Id} has no verse number {verseNumber}.");

            return verse;
        }
    }
}
