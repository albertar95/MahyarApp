using System;
using System.Collections.Generic;
using Mahyar.Domain.Common;

namespace Mahyar.Domain.PersonalStudy
{
    /// <summary>UC-16/UC-17 — the text of a personal note: trimmed, 1 to 5000 characters.</summary>
    public sealed class NoteContent : ValueObject
    {
        public const int MinLength = 1;
        public const int MaxLength = 5000;

        public string Value { get; }

        private NoteContent(string value)
        {
            Value = value;
        }

        public static NoteContent Create(string value)
        {
            if (string.IsNullOrWhiteSpace(value))
                throw new ArgumentException("Note content cannot be empty.", nameof(value));

            value = value.Trim();

            if (value.Length < MinLength || value.Length > MaxLength)
                throw new ArgumentException(
                    $"Note content must be between {MinLength} and {MaxLength} characters.",
                    nameof(value));

            return new NoteContent(value);
        }

        protected override IEnumerable<object?> GetEqualityComponents()
        {
            yield return Value;
        }

        public override string ToString() => Value;
    }
}
