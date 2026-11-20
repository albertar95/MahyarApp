using System;
using System.Collections.Generic;
using Mahyar.Domain.Common;
using Mahyar.Domain.SharedKernel;

namespace Mahyar.Domain.Reading
{
    /// <summary>An inclusive range of Quranic text, from one Verse to another.</summary>
    public sealed class ReadingRange : ValueObject
    {
        public VerseReference From { get; }
        public VerseReference To { get; }

        // EF Core materialisation only.
        private ReadingRange()
        {
            From = null!;
            To = null!;
        }

        private ReadingRange(VerseReference from, VerseReference to)
        {
            From = from;
            To = to;
        }

        public static ReadingRange Create(VerseReference from, VerseReference to)
        {
            if (to.Surah < from.Surah || (to.Surah == from.Surah && to.Verse < from.Verse))
                throw new ArgumentException("The end of a reading range cannot come before its start.");

            return new ReadingRange(from, to);
        }

        /// <summary>The full Quran, Surah 1 Verse 1 through Surah 114's last verse.</summary>
        public static ReadingRange WholeQuran(VerseNumber lastVerseOfSurah114) =>
            Create(
                VerseReference.Create(1, 1),
                VerseReference.Create(114, lastVerseOfSurah114));

        protected override IEnumerable<object?> GetEqualityComponents()
        {
            yield return From;
            yield return To;
        }

        public override string ToString() => $"{From} - {To}";
    }
}
