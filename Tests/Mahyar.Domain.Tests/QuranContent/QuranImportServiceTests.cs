using System;
using System.Collections.Generic;
using System.Linq;
using Mahyar.Domain.QuranContent;
using Mahyar.Domain.QuranContent.Services;
using Mahyar.Domain.SharedKernel;
using Xunit;

namespace Mahyar.Domain.Tests.QuranContent
{
    /// <summary>UC-48 Quran import service tests.</summary>
    public class QuranImportServiceTests
    {
        private static VerseImportData Verse(int number, string text = "verse", int juz = 1, int hizb = 1, int page = 1, int ruku = 1) =>
            new(number, text, juz, hizb, page, ruku);

        private static SurahImportData Import(IReadOnlyList<VerseImportData> verses, int number = 1, string arabicName = "الفاتحة") =>
            new(number, arabicName, "Al-Fatihah", "The Opening", RevelationType.Meccan, 5, verses);

        private static IReadOnlyList<VerseImportData> SevenVerses() =>
            Enumerable.Range(1, 7).Select(n => Verse(n, $"verse {n}")).ToList();

        [Fact]
        public void CreateSurah_BuildsSurahWithVersesInOrder_AndCorrectReferences()
        {
            var surah = new QuranImportService().CreateSurah(Import(SevenVerses()));

            Assert.Equal(7, surah.NumberOfVerses);
            Assert.Equal(new[] { 1, 2, 3, 4, 5, 6, 7 }, surah.Verses.Select(v => v.Id.Verse.Value).ToArray());
            Assert.Equal(VerseReference.Create(1, 7), surah.GetVerse(VerseNumber.Create(7)).Id);
            Assert.Equal("verse 3", surah.GetVerse(VerseNumber.Create(3)).ArabicText);
        }

        [Fact]
        public void CreateSurah_CarriesSurahIdentityNamesAndRevelation()
        {
            var surah = new QuranImportService().CreateSurah(Import(SevenVerses()));

            Assert.Equal(1, surah.Id.Value);
            Assert.Equal("الفاتحة", surah.ArabicName);
            Assert.Equal("Al-Fatihah", surah.TransliteratedName);
            Assert.Equal("The Opening", surah.EnglishMeaning);
            Assert.Equal(RevelationType.Meccan, surah.Revelation.Type);
            Assert.Equal(5, surah.Revelation.OrderOfRevelation);
        }

        [Fact]
        public void CreateSurah_CarriesStructuralNumbersOntoEachVerse()
        {
            var verses = new List<VerseImportData>
            {
                Verse(1, juz: 1, hizb: 1, page: 1, ruku: 1),
                Verse(2, juz: 2, hizb: 3, page: 604, ruku: 9),
            };

            var surah = new QuranImportService().CreateSurah(Import(verses));

            var second = surah.GetVerse(VerseNumber.Create(2));
            Assert.Equal(2, second.Juz.Value);
            Assert.Equal(3, second.Hizb.Value);
            Assert.Equal(604, second.Page.Value);
            Assert.Equal(9, second.Ruku.Value);
        }

        [Fact]
        public void CreateSurah_EmptyVerses_Throws()
        {
            var ex = Assert.Throws<ArgumentException>(() =>
                new QuranImportService().CreateSurah(Import(new List<VerseImportData>())));

            Assert.Equal("data", ex.ParamName);
            Assert.StartsWith("A surah must have at least one verse.", ex.Message);
        }

        [Fact]
        public void CreateSurah_GapInNumbering_Throws()
        {
            var verses = new List<VerseImportData> { Verse(1), Verse(2), Verse(4) };

            var ex = Assert.Throws<ArgumentException>(() =>
                new QuranImportService().CreateSurah(Import(verses)));

            Assert.Equal("data", ex.ParamName);
            Assert.StartsWith("Verse numbers must be contiguous and start at 1.", ex.Message);
        }

        [Fact]
        public void CreateSurah_NumberingNotStartingAtOne_Throws()
        {
            var verses = new List<VerseImportData> { Verse(2), Verse(3) };

            var ex = Assert.Throws<ArgumentException>(() =>
                new QuranImportService().CreateSurah(Import(verses)));

            Assert.Equal("data", ex.ParamName);
            Assert.StartsWith("Verse numbers must be contiguous and start at 1.", ex.Message);
        }

        [Fact]
        public void CreateSurah_EmptyVerseText_Throws()
        {
            var verses = new List<VerseImportData> { Verse(1), Verse(2, text: "   ") };

            var ex = Assert.Throws<ArgumentException>(() =>
                new QuranImportService().CreateSurah(Import(verses)));

            Assert.Equal("arabicText", ex.ParamName);
            Assert.StartsWith("Verse text cannot be empty.", ex.Message);
        }

        [Fact]
        public void CreateSurah_BlankArabicName_Throws()
        {
            var ex = Assert.Throws<ArgumentException>(() =>
                new QuranImportService().CreateSurah(Import(SevenVerses(), arabicName: "   ")));

            Assert.Equal("arabicName", ex.ParamName);
            Assert.StartsWith("Arabic name is required.", ex.Message);
        }
    }
}
