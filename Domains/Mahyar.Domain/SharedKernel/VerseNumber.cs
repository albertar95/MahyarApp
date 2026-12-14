using System;
using System.Collections.Generic;
using Mahyar.Domain.Common;

namespace Mahyar.Domain.SharedKernel
{
    /// <summary>
    /// Identifies a Verse (Ayah) by its position within its Surah.
    /// </summary>
    public sealed class VerseNumber : ValueObject
    {
        public const int MinValue = 1;

        /// <summary>The longest Surah has 286 verses.</summary>
        public const int MaxValue = 286;

        public int Value { get; }

        private VerseNumber(int value)
        {
            Value = value;
        }

        public static VerseNumber Create(int value)
        {
            if (value < MinValue || value > MaxValue)
                throw new ArgumentOutOfRangeException(
                    nameof(value),
                    value,
                    $"Verse number must be between {MinValue} and {MaxValue}.");

            return new VerseNumber(value);
        }

        protected override IEnumerable<object?> GetEqualityComponents()
        {
            yield return Value;
        }

        public override string ToString() => Value.ToString();

        public static implicit operator int(VerseNumber verseNumber) => verseNumber.Value;
    }
}
