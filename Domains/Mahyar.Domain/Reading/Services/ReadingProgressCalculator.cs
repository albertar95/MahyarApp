using System;
using Mahyar.Domain.SharedKernel;

namespace Mahyar.Domain.Reading.Services
{
    /// <summary>
    /// UC-24 Complete Reading Session: calculates how far the reader has progressed through a goal's target.
    /// Business rule: "Progress cannot exceed the defined target." Rules as set in decision F31.
    /// Stateless: it reads the goal and position it is given and never mutates an aggregate.
    /// </summary>
    public sealed class ReadingProgressCalculator
    {
        private readonly IQuranStructure _quranStructure;

        public ReadingProgressCalculator(IQuranStructure quranStructure)
        {
            ArgumentNullException.ThrowIfNull(quranStructure);

            _quranStructure = quranStructure;
        }

        /// <summary>
        /// UC-24 step 3: progress of the target after the reader's last position.
        /// Before the target start the result is NotStarted; at or after the target end it is 100 %,
        /// with the position clamped to the target end. Otherwise the percentage is the verses read
        /// from the target start through <paramref name="lastPosition"/> (inclusive, Quran order)
        /// over all verses of the target, rounded to two decimals.
        /// </summary>
        public ReadingProgress Calculate(ReadingGoal goal, VerseReference lastPosition)
        {
            ArgumentNullException.ThrowIfNull(goal);
            ArgumentNullException.ThrowIfNull(lastPosition);

            if (lastPosition.Verse.Value > _quranStructure.VerseCount(lastPosition.Surah))
                throw new ArgumentException("The position is not a valid Quranic verse.", nameof(lastPosition));

            var target = goal.Target;

            if (CompareVerses(lastPosition, target.From) < 0)
                return ReadingProgress.NotStarted();

            if (CompareVerses(lastPosition, target.To) >= 0)
                return ReadingProgress.Create(target.To, 100);

            var read = CountVerses(target.From, lastPosition);
            var total = CountVerses(target.From, target.To);
            var percentage = Math.Round(read * 100.0 / total, 2);

            return ReadingProgress.Create(lastPosition, percentage);
        }

        /// <summary>Counts the verses from <paramref name="first"/> to <paramref name="last"/> inclusive, in Quran order.</summary>
        private int CountVerses(VerseReference first, VerseReference last)
        {
            var count = 0;

            for (var surah = first.Surah.Value; surah <= last.Surah.Value; surah++)
            {
                var surahNumber = SurahNumber.Create(surah);
                var startVerse = surah == first.Surah.Value ? first.Verse.Value : 1;
                var endVerse = surah == last.Surah.Value
                    ? last.Verse.Value
                    : _quranStructure.VerseCount(surahNumber);

                count += endVerse - startVerse + 1;
            }

            return count;
        }

        private static int CompareVerses(VerseReference left, VerseReference right)
        {
            var bySurah = left.Surah.Value.CompareTo(right.Surah.Value);

            return bySurah != 0 ? bySurah : left.Verse.Value.CompareTo(right.Verse.Value);
        }
    }
}
