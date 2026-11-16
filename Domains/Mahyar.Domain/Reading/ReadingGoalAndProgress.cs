using System;
using System.Collections.Generic;
using Mahyar.Domain.Common;
using Mahyar.Domain.SharedKernel;

namespace Mahyar.Domain.Reading
{
    public enum ReadingFrequency
    {
        Daily = 1,
        Weekly = 2,
        Custom = 3
    }

    /// <summary>What a ReadingPlan is trying to achieve, and by when.</summary>
    public sealed class ReadingGoal : ValueObject
    {
        public ReadingRange Target { get; }
        public ReadingFrequency Frequency { get; }
        public DateOnly? Deadline { get; }

        // EF Core materialisation only.
        private ReadingGoal()
        {
            Target = null!;
        }

        private ReadingGoal(ReadingRange target, ReadingFrequency frequency, DateOnly? deadline)
        {
            Target = target;
            Frequency = frequency;
            Deadline = deadline;
        }

        public static ReadingGoal Create(ReadingRange target, ReadingFrequency frequency, DateOnly? deadline)
        {
            // UC-21: a goal needs a valid target range and a known frequency.
            ArgumentNullException.ThrowIfNull(target);
            if (!Enum.IsDefined(frequency))
                throw new ArgumentOutOfRangeException(nameof(frequency), frequency, "Unknown reading frequency.");

            return new ReadingGoal(target, frequency, deadline);
        }

        protected override IEnumerable<object?> GetEqualityComponents()
        {
            yield return Target;
            yield return Frequency;
            yield return Deadline;
        }
    }

    /// <summary>How far a user has progressed through a ReadingGoal's target range.</summary>
    public sealed class ReadingProgress : ValueObject
    {
        public VerseReference? CurrentPosition { get; }
        public double PercentageComplete { get; }

        // EF Core materialisation only.
        private ReadingProgress()
        {
        }

        private ReadingProgress(VerseReference? currentPosition, double percentageComplete)
        {
            CurrentPosition = currentPosition;
            PercentageComplete = percentageComplete;
        }

        public static ReadingProgress NotStarted() => new(null, 0);

        public static ReadingProgress Create(VerseReference currentPosition, double percentageComplete)
        {
            if (percentageComplete is < 0 or > 100)
                throw new ArgumentOutOfRangeException(
                    nameof(percentageComplete), percentageComplete, "Progress must be between 0 and 100.");

            return new ReadingProgress(currentPosition, percentageComplete);
        }

        public bool IsComplete => PercentageComplete >= 100;

        protected override IEnumerable<object?> GetEqualityComponents()
        {
            yield return CurrentPosition;
            yield return PercentageComplete;
        }
    }

    /// <summary>Wall-clock time spent in a single reading session.</summary>
    public sealed class ReadingDuration : ValueObject
    {
        public TimeSpan Value { get; }

        private ReadingDuration(TimeSpan value)
        {
            Value = value;
        }

        public static ReadingDuration Create(TimeSpan value)
        {
            if (value < TimeSpan.Zero)
                throw new ArgumentOutOfRangeException(nameof(value), value, "Duration cannot be negative.");

            return new ReadingDuration(value);
        }

        protected override IEnumerable<object?> GetEqualityComponents()
        {
            yield return Value;
        }
    }
}
