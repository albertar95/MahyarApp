using System.Collections.Generic;
using Mahyar.Domain.Common;

namespace Mahyar.Domain.SharedKernel
{
    /// <summary>
    /// Uniquely identifies a single Verse across the whole domain (Surah + Verse number).
    /// This is the shared identity used by Bookmark, Note, Reflection, AI Assistant
    /// and every other Context that needs to point at a specific piece of Quranic text,
    /// without depending on the Quran Content aggregate itself.
    /// </summary>
    public sealed class VerseReference : ValueObject
    {
        public SurahNumber Surah { get; }
        public VerseNumber Verse { get; }

        private VerseReference(SurahNumber surah, VerseNumber verse)
        {
            Surah = surah;
            Verse = verse;
        }

        public static VerseReference Create(SurahNumber surah, VerseNumber verse)
        {
            return new VerseReference(surah, verse);
        }

        public static VerseReference Create(int surah, int verse)
        {
            return new VerseReference(SurahNumber.Create(surah), VerseNumber.Create(verse));
        }

        protected override IEnumerable<object?> GetEqualityComponents()
        {
            yield return Surah;
            yield return Verse;
        }

        public override string ToString() => $"{Surah}:{Verse}";
    }
}
