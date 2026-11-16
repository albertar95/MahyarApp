using System;
using Mahyar.Domain.Reading;
using Mahyar.Domain.SharedKernel;
using Xunit;

namespace Mahyar.Domain.Tests.Reading
{
    public class ReadingGoalTests
    {
        private static ReadingRange ValidRange() =>
            ReadingRange.Create(VerseReference.Create(1, 1), VerseReference.Create(2, 5));

        [Fact]
        public void Create_NullTarget_ThrowsArgumentNullException()
        {
            var ex = Assert.Throws<ArgumentNullException>(() =>
                ReadingGoal.Create(null!, ReadingFrequency.Daily, null));

            Assert.Equal("target", ex.ParamName);
        }

        [Fact]
        public void Create_UndefinedFrequency_ThrowsArgumentOutOfRangeException()
        {
            var ex = Assert.Throws<ArgumentOutOfRangeException>(() =>
                ReadingGoal.Create(ValidRange(), (ReadingFrequency)99, null));

            Assert.Equal("frequency", ex.ParamName);
            Assert.StartsWith("Unknown reading frequency.", ex.Message);
        }

        [Fact]
        public void ReadingProgressCreate_Above100_ThrowsArgumentOutOfRangeException()
        {
            var ex = Assert.Throws<ArgumentOutOfRangeException>(() =>
                ReadingProgress.Create(VerseReference.Create(1, 1), 101));

            Assert.Equal("percentageComplete", ex.ParamName);
            Assert.StartsWith("Progress must be between 0 and 100.", ex.Message);
        }
    }
}
