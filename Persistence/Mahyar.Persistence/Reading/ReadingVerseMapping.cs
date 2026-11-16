using Mahyar.Domain.SharedKernel;
using Mahyar.Persistence.QuranContent;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace Mahyar.Persistence.Reading
{
    /// <summary>
    /// Shared mapping of the VerseReference owned type (ADR-001 point 4): two smallint columns,
    /// used for the four ReadingRange columns, ReadingProgress.CurrentPosition and ReadingSession.LastPosition.
    /// Both properties are get-only, so they are mapped explicitly (ADR-001 point 6); EF Core builds the
    /// value through the private constructor whose parameters are named surah and verse.
    /// </summary>
    internal static class ReadingVerseMapping
    {
        /// <summary>Maps the Surah and Verse properties. A null column name keeps the EF Core owned-type default.</summary>
        public static void Configure<TOwner>(
            OwnedNavigationBuilder<TOwner, VerseReference> builder,
            string? surahColumn,
            string? verseColumn)
            where TOwner : class
        {
            var surah = builder.Property(reference => reference.Surah)
                .HasConversion(new SurahNumberConverter())
                .IsRequired();
            if (surahColumn is not null)
            {
                surah.HasColumnName(surahColumn);
            }

            var verse = builder.Property(reference => reference.Verse)
                .HasConversion(new VerseNumberConverter())
                .IsRequired();
            if (verseColumn is not null)
            {
                verse.HasColumnName(verseColumn);
            }
        }

        /// <summary>VerseNumber stored as smallint (the longest Surah has 286 verses).</summary>
        private sealed class VerseNumberConverter : ValueConverter<VerseNumber, short>
        {
            public VerseNumberConverter()
                : base(model => (short)model.Value, value => VerseNumber.Create(value))
            {
            }
        }
    }
}
