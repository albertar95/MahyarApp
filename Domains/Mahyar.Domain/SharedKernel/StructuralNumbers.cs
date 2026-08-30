using System;
using System.Collections.Generic;
using Mahyar.Domain.Common;

namespace Mahyar.Domain.SharedKernel
{
    /// <summary>Identifies one of the 30 Juz' (Para) divisions of the Quran.</summary>
    public sealed class JuzNumber : ValueObject
    {
        public const int MinValue = 1;
        public const int MaxValue = 30;

        public int Value { get; }

        private JuzNumber(int value) => Value = value;

        public static JuzNumber Create(int value)
        {
            if (value < MinValue || value > MaxValue)
                throw new ArgumentOutOfRangeException(nameof(value), value,
                    $"Juz number must be between {MinValue} and {MaxValue}.");

            return new JuzNumber(value);
        }

        protected override IEnumerable<object?> GetEqualityComponents()
        {
            yield return Value;
        }

        public override string ToString() => Value.ToString();
    }

    /// <summary>Identifies one of the 60 Hizb divisions of the Quran.</summary>
    public sealed class HizbNumber : ValueObject
    {
        public const int MinValue = 1;
        public const int MaxValue = 60;

        public int Value { get; }

        private HizbNumber(int value) => Value = value;

        public static HizbNumber Create(int value)
        {
            if (value < MinValue || value > MaxValue)
                throw new ArgumentOutOfRangeException(nameof(value), value,
                    $"Hizb number must be between {MinValue} and {MaxValue}.");

            return new HizbNumber(value);
        }

        protected override IEnumerable<object?> GetEqualityComponents()
        {
            yield return Value;
        }

        public override string ToString() => Value.ToString();
    }

    /// <summary>
    /// Identifies a Mushaf page. Bounded to the 604-page standard Madani Mushaf layout;
    /// if Mahyar later supports other Mushaf layouts this should become configurable.
    /// </summary>
    public sealed class PageNumber : ValueObject
    {
        public const int MinValue = 1;
        public const int MaxValue = 604;

        public int Value { get; }

        private PageNumber(int value) => Value = value;

        public static PageNumber Create(int value)
        {
            if (value < MinValue || value > MaxValue)
                throw new ArgumentOutOfRangeException(nameof(value), value,
                    $"Page number must be between {MinValue} and {MaxValue}.");

            return new PageNumber(value);
        }

        protected override IEnumerable<object?> GetEqualityComponents()
        {
            yield return Value;
        }

        public override string ToString() => Value.ToString();
    }

    /// <summary>Identifies a Ruku (thematic paragraph grouping) within the Quran.</summary>
    public sealed class RukuNumber : ValueObject
    {
        public const int MinValue = 1;

        public int Value { get; }

        private RukuNumber(int value) => Value = value;

        public static RukuNumber Create(int value)
        {
            if (value < MinValue)
                throw new ArgumentOutOfRangeException(nameof(value), value,
                    $"Ruku number must be at least {MinValue}.");

            return new RukuNumber(value);
        }

        protected override IEnumerable<object?> GetEqualityComponents()
        {
            yield return Value;
        }

        public override string ToString() => Value.ToString();
    }
}
