using System;
using System.Collections.Generic;
using Mahyar.Domain.Common;

namespace Mahyar.Domain.SharedKernel
{
    /// <summary>
    /// Identifies a Surah by its canonical position in the Quran (1 - 114).
    /// </summary>
    public sealed class SurahNumber : ValueObject
    {
        public const int MinValue = 1;
        public const int MaxValue = 114;

        public int Value { get; }

        private SurahNumber(int value)
        {
            Value = value;
        }

        public static SurahNumber Create(int value)
        {
            if (value < MinValue || value > MaxValue)
                throw new ArgumentOutOfRangeException(
                    nameof(value),
                    value,
                    $"Surah number must be between {MinValue} and {MaxValue}.");

            return new SurahNumber(value);
        }

        protected override IEnumerable<object?> GetEqualityComponents()
        {
            yield return Value;
        }

        public override string ToString() => Value.ToString();

        public static implicit operator int(SurahNumber surahNumber) => surahNumber.Value;
    }
}
