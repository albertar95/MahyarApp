using System;
using System.Collections.Generic;
using Mahyar.Domain.Common;

namespace Mahyar.Domain.SharedKernel
{
    /// <summary>
    /// An ISO 639-1 language code (e.g. "ar", "en", "fa"), used both for user
    /// language preference and for tagging Translation / Tafsir content.
    /// </summary>
    public sealed class Language : ValueObject
    {
        public string Code { get; }

        private Language(string code)
        {
            Code = code;
        }

        public static Language Create(string code)
        {
            if (string.IsNullOrWhiteSpace(code))
                throw new ArgumentException("Language code cannot be empty.", nameof(code));

            code = code.Trim().ToLowerInvariant();

            if (code.Length is < 2 or > 5)
                throw new ArgumentException(
                    "Language code must be a valid ISO 639-1/639-2 style code.", nameof(code));

            return new Language(code);
        }

        public static Language Arabic => Create("ar");
        public static Language English => Create("en");
        public static Language Persian => Create("fa");

        protected override IEnumerable<object?> GetEqualityComponents()
        {
            yield return Code;
        }

        public override string ToString() => Code;
    }
}
