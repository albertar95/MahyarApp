using System;
using System.Collections.Generic;
using Mahyar.Domain.Common;

namespace Mahyar.Domain.PersonalStudy
{
    /// <summary>UC-14 — the name of a bookmark collection: trimmed, 1 to 100 characters.</summary>
    public sealed class CollectionName : ValueObject
    {
        public const int MinLength = 1;
        public const int MaxLength = 100;

        public string Value { get; }

        private CollectionName(string value)
        {
            Value = value;
        }

        public static CollectionName Create(string value)
        {
            if (string.IsNullOrWhiteSpace(value))
                throw new ArgumentException("Collection name cannot be empty.", nameof(value));

            value = value.Trim();

            if (value.Length < MinLength || value.Length > MaxLength)
                throw new ArgumentException(
                    $"Collection name must be between {MinLength} and {MaxLength} characters.",
                    nameof(value));

            return new CollectionName(value);
        }

        protected override IEnumerable<object?> GetEqualityComponents()
        {
            yield return Value;
        }

        public override string ToString() => Value;
    }
}
