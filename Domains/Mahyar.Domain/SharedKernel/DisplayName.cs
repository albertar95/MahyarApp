using System;
using System.Collections.Generic;
using Mahyar.Domain.Common;

namespace Mahyar.Domain.SharedKernel
{
    public sealed class DisplayName : ValueObject
    {
        public const int MinLength = 2;
        public const int MaxLength = 50;

        public string Value { get; }

        private DisplayName(string value)
        {
            Value = value;
        }

        public static DisplayName Create(string value)
        {
            if (string.IsNullOrWhiteSpace(value))
                throw new ArgumentException("Display name cannot be empty.", nameof(value));

            value = value.Trim();

            if (value.Length < MinLength || value.Length > MaxLength)
                throw new ArgumentException(
                    $"Display name must be between {MinLength} and {MaxLength} characters.",
                    nameof(value));

            return new DisplayName(value);
        }

        protected override IEnumerable<object?> GetEqualityComponents()
        {
            yield return Value;
        }

        public override string ToString() => Value;
    }
}
