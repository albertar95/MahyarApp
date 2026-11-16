using Mahyar.Domain.QuranContent;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Mahyar.Persistence.QuranContent
{
    internal sealed class SurahConfiguration : IEntityTypeConfiguration<Surah>
    {
        public const string Schema = "quran";

        public void Configure(EntityTypeBuilder<Surah> builder)
        {
            builder.ToTable("Surahs", Schema);

            builder.HasKey(surah => surah.Id);
            builder.Property(surah => surah.Id)
                .HasColumnName("Number")
                .HasConversion(new SurahNumberConverter())
                .ValueGeneratedNever();

            builder.Ignore(surah => surah.DomainEvents);
            builder.Ignore(surah => surah.NumberOfVerses);

            builder.Property(surah => surah.ArabicName)
                .HasMaxLength(64)
                .IsUnicode(true)
                .IsRequired();

            builder.Property(surah => surah.TransliteratedName)
                .HasMaxLength(64)
                .IsUnicode(true)
                .IsRequired();

            builder.Property(surah => surah.EnglishMeaning)
                .HasMaxLength(128)
                .IsUnicode(true)
                .IsRequired();

            builder.OwnsOne(surah => surah.Revelation, revelation =>
            {
                revelation.Property(r => r.Type)
                    .HasColumnName("RevelationType")
                    .HasConversion<string>()
                    .HasMaxLength(16)
                    .IsUnicode(true)
                    .IsRequired();

                revelation.Property(r => r.OrderOfRevelation)
                    .HasColumnName("OrderOfRevelation")
                    .HasConversion(new SmallIntConverter());
            });
            builder.Navigation(surah => surah.Revelation).IsRequired();

            // Verse rows are loaded only through Surah, via the _verses backing field (ADR-001 points 5, 6).
            // The shadow foreign key property "SurahNumber" is configured in VerseConfiguration.
            builder.HasMany(surah => surah.Verses)
                .WithOne()
                .HasForeignKey(VerseConfiguration.SurahNumberProperty)
                .IsRequired()
                .OnDelete(DeleteBehavior.Cascade);
            builder.Navigation(surah => surah.Verses)
                .HasField("_verses")
                .UsePropertyAccessMode(PropertyAccessMode.Field);
        }
    }
}
