using System;
using System.Collections.Generic;
using Mahyar.Domain.Reading;
using Mahyar.Domain.Reading.Services;
using Mahyar.Domain.SharedKernel;
using Xunit;

namespace Mahyar.Domain.Tests.Reading
{
    /// <summary>Tests for the UC-24 progress rules (decision F31).</summary>
    public class ReadingProgressCalculatorTests
    {
        private readonly ReadingProgressCalculator _calculator = new(new FakeQuranStructure());

        [Fact]
        public void Calculate_InsideOneSurah_GivesVersesReadOverTheTarget()
        {
            // UC-24: 1:1-1:7, last position 1:3 -> 3 of 7 verses.
            var progress = _calculator.Calculate(Goal(1, 1, 1, 7), VerseReference.Create(1, 3));

            Assert.Equal(VerseReference.Create(1, 3), progress.CurrentPosition);
            Assert.Equal(42.86, progress.PercentageComplete);
        }

        [Fact]
        public void Calculate_AcrossSurahs_CountsVersesInQuranOrder()
        {
            // UC-24: 1:6-2:3 is 1:6, 1:7, 2:1, 2:2, 2:3 (5 verses); last position 2:1 -> 3 of 5.
            var progress = _calculator.Calculate(Goal(1, 6, 2, 3), VerseReference.Create(2, 1));

            Assert.Equal(VerseReference.Create(2, 1), progress.CurrentPosition);
            Assert.Equal(60, progress.PercentageComplete);
        }

        [Fact]
        public void Calculate_PositionEqualToStart_CountsOneVerse()
        {
            // UC-24: the start verse itself is read, so 1 of 7 verses.
            var progress = _calculator.Calculate(Goal(1, 1, 1, 7), VerseReference.Create(1, 1));

            Assert.Equal(VerseReference.Create(1, 1), progress.CurrentPosition);
            Assert.Equal(14.29, progress.PercentageComplete);
        }

        [Fact]
        public void Calculate_PositionBeforeStart_GivesNotStarted()
        {
            // UC-24: the target starts at 1:6, so 1:5 is before it and nothing is read.
            var progress = _calculator.Calculate(Goal(1, 6, 2, 3), VerseReference.Create(1, 5));

            Assert.Null(progress.CurrentPosition);
            Assert.Equal(0, progress.PercentageComplete);
        }

        [Fact]
        public void Calculate_PositionAtEnd_Gives100AndTheTargetEnd()
        {
            var progress = _calculator.Calculate(Goal(1, 1, 1, 7), VerseReference.Create(1, 7));

            Assert.Equal(VerseReference.Create(1, 7), progress.CurrentPosition);
            Assert.Equal(100, progress.PercentageComplete);
            Assert.True(progress.IsComplete);
        }

        [Fact]
        public void Calculate_PositionBeyondEnd_IsClampedTo100AndTheTargetEnd()
        {
            // UC-24: the target ends at 1:3; a position in 2:5 is past it, so progress stays at the target end.
            var progress = _calculator.Calculate(Goal(1, 1, 1, 3), VerseReference.Create(2, 5));

            Assert.Equal(VerseReference.Create(1, 3), progress.CurrentPosition);
            Assert.Equal(100, progress.PercentageComplete);
        }

        [Fact]
        public void Calculate_InvalidVerse_ThrowsArgumentExceptionForLastPosition()
        {
            // Surah 1 has 7 verses, so 1:8 is not a valid Quranic verse.
            var ex = Assert.Throws<ArgumentException>(
                () => _calculator.Calculate(Goal(1, 1, 1, 7), VerseReference.Create(1, 8)));

            Assert.Equal("lastPosition", ex.ParamName);
            Assert.Contains("The position is not a valid Quranic verse.", ex.Message);
        }

        private static ReadingGoal Goal(int fromSurah, int fromVerse, int toSurah, int toVerse) =>
            ReadingGoal.Create(
                ReadingRange.Create(
                    VerseReference.Create(fromSurah, fromVerse),
                    VerseReference.Create(toSurah, toVerse)),
                ReadingFrequency.Daily,
                null);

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
