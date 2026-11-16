using System;
using System.Collections.Generic;
using Mahyar.Domain.SharedKernel;

namespace Mahyar.Domain.Reading.Services
{
    /// <summary>One scheduled reading: the verses to read on a given date.</summary>
    public sealed record ScheduledReading(DateOnly Date, ReadingRange Range);

    /// <summary>
    /// UC-21 Generate Reading Schedule and UC-22 Recalculate Schedule.
    /// Stateless: it reads the goal and progress it is given and never mutates an aggregate.
    /// </summary>
    public sealed class ReadingScheduleService
    {
        private readonly IQuranStructure _quranStructure;

        public ReadingScheduleService(IQuranStructure quranStructure)
        {
            ArgumentNullException.ThrowIfNull(quranStructure);

            _quranStructure = quranStructure;
        }

        /// <summary>
        /// UC-21: splits the goal's target into one contiguous range per slot between
        /// <paramref name="startDate"/> and the goal deadline, in Quran order.
        /// </summary>
        public IReadOnlyList<ScheduledReading> Generate(ReadingGoal goal, DateOnly startDate)
        {
            ArgumentNullException.ThrowIfNull(goal);

            var deadline = RequireDeadline(goal);
            if (deadline <= startDate)
                throw new ArgumentException("The goal deadline must be after the plan start date.", nameof(goal));

            EnsureSupportedFrequency(goal);
            EnsureTargetIsValid(goal);

            var verses = VersesBetween(goal.Target.From, goal.Target.To);

            return Distribute(verses, SlotDates(goal.Frequency, startDate, deadline));
        }

        /// <summary>
        /// UC-22: schedules the verses the user has not read yet, from <paramref name="fromDate"/>
        /// up to the goal deadline. If the progress position is before the target, the whole
        /// target is scheduled; if it is at or after the target end, nothing is left to schedule.
        /// </summary>
        public IReadOnlyList<ScheduledReading> Recalculate(ReadingGoal goal, ReadingProgress progress, DateOnly fromDate)
        {
            ArgumentNullException.ThrowIfNull(goal);
            ArgumentNullException.ThrowIfNull(progress);

            var deadline = RequireDeadline(goal);
            EnsureSupportedFrequency(goal);
            EnsureTargetIsValid(goal);

            if (fromDate > deadline)
                throw new InvalidOperationException("The goal deadline has passed.");

            var verses = RemainingVerses(goal.Target, progress.CurrentPosition);

            return Distribute(verses, SlotDates(goal.Frequency, fromDate, deadline));
        }

        private static DateOnly RequireDeadline(ReadingGoal goal)
        {
            if (goal.Deadline is not { } deadline)
                throw new ArgumentException("A schedule needs a goal deadline.", nameof(goal));

            return deadline;
        }

        private static void EnsureSupportedFrequency(ReadingGoal goal)
        {
            if (goal.Frequency == ReadingFrequency.Custom)
                throw new NotSupportedException("Custom frequency is not supported yet.");
        }

        private void EnsureTargetIsValid(ReadingGoal goal)
        {
            // UC-21: a generated schedule must not contain invalid Quranic ranges.
            var from = goal.Target.From;
            var to = goal.Target.To;

            if (from.Verse.Value > _quranStructure.VerseCount(from.Surah)
                || to.Verse.Value > _quranStructure.VerseCount(to.Surah))
            {
                throw new ArgumentException("The target contains an invalid Quranic range.", nameof(goal));
            }
        }

        /// <summary>Verses of the target that come after the progress position (UC-22).</summary>
        private List<VerseReference> RemainingVerses(ReadingRange target, VerseReference? position)
        {
            if (position is null)
                return VersesBetween(target.From, target.To);

            if (CompareVerses(position, target.From) < 0)
                return VersesBetween(target.From, target.To);

            if (CompareVerses(position, target.To) >= 0)
                return new List<VerseReference>();

            var remaining = new List<VerseReference>();
            foreach (var verse in VersesBetween(target.From, target.To))
            {
                if (CompareVerses(verse, position) > 0)
                    remaining.Add(verse);
            }

            return remaining;
        }

        /// <summary>Lists every verse from <paramref name="first"/> to <paramref name="last"/> inclusive, in Quran order.</summary>
        private List<VerseReference> VersesBetween(VerseReference first, VerseReference last)
        {
            var verses = new List<VerseReference>();

            for (var surah = first.Surah.Value; surah <= last.Surah.Value; surah++)
            {
                var surahNumber = SurahNumber.Create(surah);
                var startVerse = surah == first.Surah.Value ? first.Verse.Value : 1;
                var endVerse = surah == last.Surah.Value
                    ? last.Verse.Value
                    : _quranStructure.VerseCount(surahNumber);

                for (var verse = startVerse; verse <= endVerse; verse++)
                    verses.Add(VerseReference.Create(surah, verse));
            }

            return verses;
        }

        /// <summary>
        /// Splits the verses into contiguous ranges, one per slot. With fewer verses than slots,
        /// only the first verses.Count slots get one verse each. Otherwise the first remainder
        /// slots get one extra verse.
        /// </summary>
        private static List<ScheduledReading> Distribute(IReadOnlyList<VerseReference> verses, IReadOnlyList<DateOnly> slotDates)
        {
            var total = verses.Count;
            var used = Math.Min(total, slotDates.Count);
            var schedule = new List<ScheduledReading>(used);

            if (used == 0)
                return schedule;

            var baseSize = total / used;
            var extra = total % used;
            var index = 0;

            for (var slot = 0; slot < used; slot++)
            {
                var size = baseSize + (slot < extra ? 1 : 0);
                var range = ReadingRange.Create(verses[index], verses[index + size - 1]);

                schedule.Add(new ScheduledReading(slotDates[slot], range));
                index += size;
            }

            return schedule;
        }

        private static List<DateOnly> SlotDates(ReadingFrequency frequency, DateOnly startDate, DateOnly deadline)
        {
            var stepDays = frequency switch
            {
                ReadingFrequency.Daily => 1,
                ReadingFrequency.Weekly => 7,
                _ => throw new NotSupportedException("Custom frequency is not supported yet."),
            };

            var dates = new List<DateOnly>();
            for (var date = startDate; date <= deadline; date = date.AddDays(stepDays))
                dates.Add(date);

            return dates;
        }

        private static int CompareVerses(VerseReference left, VerseReference right)
        {
            var bySurah = left.Surah.Value.CompareTo(right.Surah.Value);

            return bySurah != 0 ? bySurah : left.Verse.Value.CompareTo(right.Verse.Value);
        }
    }
}
