using System;
using System.Linq;
using Mahyar.Domain.QuranContent;
using Mahyar.Domain.SharedKernel;
using Xunit;

namespace Mahyar.Domain.Tests.QuranContent
{
    public class SurahTests
    {
        private static Surah NewSurah(string arabicName = "الفاتحة") =>
            Surah.Create(
                SurahNumber.Create(1),
                arabicName,
                "Al-Fatiha",
                "The Opening",
                RevelationInfo.Create(RevelationType.Meccan, 5));

        private static void AddVerse(Surah surah, string text) =>
            surah.AddVerse(
                text,
                JuzNumber.Create(1),
                HizbNumber.Create(1),
                PageNumber.Create(1),
                RukuNumber.Create(1));

        [Fact]
        public void Create_TrimsNames()
        {
            var surah = Surah.Create(
                SurahNumber.Create(1),
                "  الفاتحة  ",
                "  Al-Fatiha  ",
                "  The Opening  ",
                RevelationInfo.Create(RevelationType.Meccan, 5));

            Assert.Equal("الفاتحة", surah.ArabicName);
            Assert.Equal("Al-Fatiha", surah.TransliteratedName);
            Assert.Equal("The Opening", surah.EnglishMeaning);
        }

        [Fact]
        public void Create_BlankArabicName_Throws()
        {
            var ex = Assert.Throws<ArgumentException>(() =>
                NewSurah(arabicName: "   "));

            Assert.Equal("arabicName", ex.ParamName);
            Assert.StartsWith("Arabic name is required.", ex.Message);
        }

        [Fact]
        public void AddVerse_NumbersVersesInOrderFromOne()
        {
            var surah = NewSurah();

            AddVerse(surah, "verse one");
            AddVerse(surah, "verse two");
            AddVerse(surah, "verse three");

            Assert.Equal(3, surah.NumberOfVerses);
            Assert.Equal(new[] { 1, 2, 3 }, surah.Verses.Select(v => v.Id.Verse.Value).ToArray());
            Assert.Equal("verse two", surah.GetVerse(VerseNumber.Create(2)).ArabicText);
        }

        [Fact]
        public void GetVerse_MissingNumber_Throws()
        {
            var surah = NewSurah();
            AddVerse(surah, "verse one");

            var ex = Assert.Throws<InvalidOperationException>(() =>
                surah.GetVerse(VerseNumber.Create(2)));

            Assert.Equal("Surah 1 has no verse number 2.", ex.Message);
        }

        [Fact]
        public void CorrectVerseText_ChangesVerseText()
        {
            var surah = NewSurah();
            AddVerse(surah, "original text");

            surah.CorrectVerseText(VerseNumber.Create(1), "corrected text");

            Assert.Equal("corrected text", surah.GetVerse(VerseNumber.Create(1)).ArabicText);
        }
    }
}
