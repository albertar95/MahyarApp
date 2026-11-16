using System;
using System.Collections.Generic;
using Mahyar.Domain.Reading;
using Mahyar.Domain.Reading.Services;
using Mahyar.Domain.SharedKernel;
using Xunit;

namespace Mahyar.Domain.Tests.Reading
{
    public class ReadingScheduleServiceTests
    {
        private static readonly DateOnly StartDate = new(2026, 1, 1);

        private readonly ReadingScheduleService _service = new(new FakeQuranStructure());

        [Fact]
        public void Generate_DailyWithRemainder_GivesFirstSlotsTheExtraVerses()
        {
            // Example: 1:1-1:7 over 3 days -> 3, 2, 2 verses.
            var goal = Goal(VerseRange(1, 1, 1, 7), ReadingFrequency.Daily, new DateOnly(2026, 1, 3));

            var schedule = _service.Generate(goal, StartDate);

            AssertSchedule(
                schedule,
                Slot(new DateOnly(2026, 1, 1), 1, 1, 1, 3),
                Slot(new DateOnly(2026, 1, 2), 1, 4, 1, 5),
                Slot(new DateOnly(2026, 1, 3), 1, 6, 1, 7));
        }

        [Fact]
        public void Generate_DailyEvenSplit_GivesEqualSlots()
        {
            var goal = Goal(VerseRange(2, 1, 2, 4), ReadingFrequency.Daily, new DateOnly(2026, 1, 2));

            var schedule = _service.Generate(goal, StartDate);

            AssertSchedule(
                schedule,
                Slot(new DateOnly(2026, 1, 1), 2, 1, 2, 2),
                Slot(new DateOnly(2026, 1, 2), 2, 3, 2, 4));
        }

        [Fact]
        public void Generate_Weekly_UsesSevenDaySteps_UpToDeadline()
        {
            // Slots: 2026-01-01, 01-08, 01-15. 01-22 is past the deadline of 01-20.
            var goal = Goal(VerseRange(1, 1, 1, 7), ReadingFrequency.Weekly, new DateOnly(2026, 1, 20));

            var schedule = _service.Generate(goal, StartDate);

            AssertSchedule(
                schedule,
                Slot(new DateOnly(2026, 1, 1), 1, 1, 1, 3),
                Slot(new DateOnly(2026, 1, 8), 1, 4, 1, 5),
                Slot(new DateOnly(2026, 1, 15), 1, 6, 1, 7));
        }

        [Fact]
        public void Generate_FewerVersesThanDays_GivesOneVersePerSlotOnly()
        {
            var goal = Goal(VerseRange(1, 1, 1, 3), ReadingFrequency.Daily, new DateOnly(2026, 1, 10));

            var schedule = _service.Generate(goal, StartDate);

            AssertSchedule(
                schedule,
                Slot(new DateOnly(2026, 1, 1), 1, 1, 1, 1),
                Slot(new DateOnly(2026, 1, 2), 1, 2, 1, 2),
                Slot(new DateOnly(2026, 1, 3), 1, 3, 1, 3));
        }

        [Fact]
        public void Generate_TargetSpanningTwoSurahs_IsContiguousAcrossTheBoundary()
        {
            // 1:6, 1:7, 2:1, 2:2, 2:3 -> 3 verses then 2 verses.
            var goal = Goal(VerseRange(1, 6, 2, 3), ReadingFrequency.Daily, new DateOnly(2026, 1, 2));

            var schedule = _service.Generate(goal, StartDate);

            AssertSchedule(
                schedule,
                Slot(new DateOnly(2026, 1, 1), 1, 6, 2, 1),
                Slot(new DateOnly(2026, 1, 2), 2, 2, 2, 3));
        }

        [Fact]
        public void Generate_NullDeadline_Throws()
        {
            var goal = Goal(VerseRange(1, 1, 1, 7), ReadingFrequency.Daily, null);

            var ex = Assert.Throws<ArgumentException>(() => _service.Generate(goal, StartDate));

            Assert.Equal("goal", ex.ParamName);
            Assert.StartsWith("A schedule needs a goal deadline.", ex.Message);
        }

        [Fact]
        public void Generate_DeadlineNotAfterStart_Throws()
        {
            var goal = Goal(VerseRange(1, 1, 1, 7), ReadingFrequency.Daily, StartDate);

            var ex = Assert.Throws<ArgumentException>(() => _service.Generate(goal, StartDate));

            Assert.Equal("goal", ex.ParamName);
            Assert.StartsWith("The goal deadline must be after the plan start date.", ex.Message);
        }

        [Fact]
        public void Generate_CustomFrequency_Throws()
        {
            var goal = Goal(VerseRange(1, 1, 1, 7), ReadingFrequency.Custom, new DateOnly(2026, 1, 3));

            var ex = Assert.Throws<NotSupportedException>(() => _service.Generate(goal, StartDate));

            Assert.Equal("Custom frequency is not supported yet.", ex.Message);
        }

        [Fact]
        public void Generate_VerseBeyondSurahLength_Throws()
        {
            // Surah 1 has 7 verses in the fake structure, so 1:8 is invalid.
            var goal = Goal(VerseRange(1, 1, 1, 8), ReadingFrequency.Daily, new DateOnly(2026, 1, 3));

            var ex = Assert.Throws<ArgumentException>(() => _service.Generate(goal, StartDate));

            Assert.Equal("goal", ex.ParamName);
            Assert.StartsWith("The target contains an invalid Quranic range.", ex.Message);
        }

        [Fact]
        public void Recalculate_PositionInsideTarget_SchedulesOnlyVersesAfterPosition()
        {
            // Read through 1:3. Remaining 1:4-1:7 over 3 days from 01-02 -> 2, 1, 1 verses.
            var goal = Goal(VerseRange(1, 1, 1, 7), ReadingFrequency.Daily, new DateOnly(2026, 1, 4));
            var progress = ReadingProgress.Create(VerseReference.Create(1, 3), 40);

            var schedule = _service.Recalculate(goal, progress, new DateOnly(2026, 1, 2));

            AssertSchedule(
                schedule,
                Slot(new DateOnly(2026, 1, 2), 1, 4, 1, 5),
                Slot(new DateOnly(2026, 1, 3), 1, 6, 1, 6),
                Slot(new DateOnly(2026, 1, 4), 1, 7, 1, 7));
        }

        [Fact]
        public void Recalculate_PositionAtTargetEnd_ReturnsEmpty()
        {
            var goal = Goal(VerseRange(1, 1, 1, 7), ReadingFrequency.Daily, new DateOnly(2026, 1, 4));
            var progress = ReadingProgress.Create(VerseReference.Create(1, 7), 100);

            var schedule = _service.Recalculate(goal, progress, new DateOnly(2026, 1, 2));

            Assert.Empty(schedule);
        }

        [Fact]
        public void Recalculate_PositionBeforeTargetStart_SchedulesWholeTarget()
        {
            var goal = Goal(VerseRange(2, 1, 2, 3), ReadingFrequency.Daily, new DateOnly(2026, 1, 3));
            var progress = ReadingProgress.Create(VerseReference.Create(1, 5), 10);

            var schedule = _service.Recalculate(goal, progress, StartDate);

            AssertSchedule(
                schedule,
                Slot(new DateOnly(2026, 1, 1), 2, 1, 2, 1),
                Slot(new DateOnly(2026, 1, 2), 2, 2, 2, 2),
                Slot(new DateOnly(2026, 1, 3), 2, 3, 2, 3));
        }

        [Fact]
        public void Recalculate_NotStarted_SchedulesWholeTarget()
        {
            var goal = Goal(VerseRange(1, 1, 1, 7), ReadingFrequency.Daily, new DateOnly(2026, 1, 3));

            var schedule = _service.Recalculate(goal, ReadingProgress.NotStarted(), StartDate);

            AssertSchedule(
                schedule,
                Slot(new DateOnly(2026, 1, 1), 1, 1, 1, 3),
                Slot(new DateOnly(2026, 1, 2), 1, 4, 1, 5),
                Slot(new DateOnly(2026, 1, 3), 1, 6, 1, 7));
        }

        [Fact]
        public void Recalculate_FromDateEqualsDeadline_GivesOneSlotWithAllRemainingVerses()
        {
            var deadline = new DateOnly(2026, 1, 5);
            var goal = Goal(VerseRange(1, 1, 1, 7), ReadingFrequency.Daily, deadline);

            var schedule = _service.Recalculate(goal, ReadingProgress.NotStarted(), deadline);

            AssertSchedule(schedule, Slot(deadline, 1, 1, 1, 7));
        }

        [Fact]
        public void Recalculate_FromDateAfterDeadline_Throws()
        {
            var goal = Goal(VerseRange(1, 1, 1, 7), ReadingFrequency.Daily, new DateOnly(2026, 1, 3));

            var ex = Assert.Throws<InvalidOperationException>(() =>
                _service.Recalculate(goal, ReadingProgress.NotStarted(), new DateOnly(2026, 1, 4)));

            Assert.Equal("The goal deadline has passed.", ex.Message);
        }

        private static ReadingRange VerseRange(int fromSurah, int fromVerse, int toSurah, int toVerse) =>
            ReadingRange.Create(VerseReference.Create(fromSurah, fromVerse), VerseReference.Create(toSurah, toVerse));

        private static ReadingGoal Goal(ReadingRange target, ReadingFrequency frequency, DateOnly? deadline) =>
            ReadingGoal.Create(target, frequency, deadline);

        private static ScheduledReading Slot(DateOnly date, int fromSurah, int fromVerse, int toSurah, int toVerse) =>
            new(date, VerseRange(fromSurah, fromVerse, toSurah, toVerse));

        private static void AssertSchedule(IReadOnlyList<ScheduledReading> actual, params ScheduledReading[] expected)
        {
            Assert.Equal<ScheduledReading>(expected, actual);
        }

        private sealed class FakeQuranStructure : IQuranStructure
        {
            private static readonly Dictionary<int, int> VerseCounts = new()
            {
                [1] = 7,
                [2] = 286,
                [3] = 200,
            };

            public int VerseCount(SurahNumber surah) => VerseCounts[surah.Value];
        }
    }
}
