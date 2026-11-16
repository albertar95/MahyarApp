using Mahyar.Domain.SharedKernel;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace Mahyar.Persistence.QuranContent
{
    /// <summary>
    /// VerseReference stored as one int: surah * 1000 + verse (ADR-001 point 5).
    /// No Surah has 1000 or more verses, so the encoding is unambiguous (1:7 becomes 1007).
    /// </summary>
    internal sealed class VerseReferenceConverter : ValueConverter<VerseReference, int>
    {
        public const int SurahFactor = 1000;

        public VerseReferenceConverter()
            : base(
                model => model.Surah.Value * SurahFactor + model.Verse.Value,
                value => VerseReference.Create(value / SurahFactor, value % SurahFactor))
        {
        }
    }
}
