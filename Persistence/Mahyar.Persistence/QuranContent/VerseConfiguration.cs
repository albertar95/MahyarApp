using Mahyar.Domain.QuranContent;
using Mahyar.Domain.SharedKernel;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Mahyar.Persistence.QuranContent
{
    internal sealed class VerseConfiguration : IEntityTypeConfiguration<Verse>
    {
        /// <summary>Name of the shadow foreign key property to quran.Surahs.</summary>
        public const string SurahNumberProperty = "SurahNumber";

        public void Configure(EntityTypeBuilder<Verse> builder)
        {
            builder.ToTable("Verses", SurahConfiguration.Schema);

            builder.HasKey(verse => verse.Id);
            builder.Property(verse => verse.Id)
                .HasColumnName("Id")
                .HasConversion(new VerseReferenceConverter())
                .ValueGeneratedNever();

            builder.Ignore(verse => verse.DomainEvents);

            builder.Property<SurahNumber>(SurahNumberProperty)
                .HasConversion(new SurahNumberConverter())
                .IsRequired();
            builder.HasIndex(SurahNumberProperty);

            builder.Property(verse => verse.ArabicText)
                .IsUnicode(true)
                .IsRequired();

            builder.Property(verse => verse.Juz)
                .HasConversion(new JuzNumberConverter())
                .IsRequired();

            builder.Property(verse => verse.Hizb)
                .HasConversion(new HizbNumberConverter())
                .IsRequired();

            builder.Property(verse => verse.Page)
                .HasConversion(new PageNumberConverter())
                .IsRequired();

            builder.Property(verse => verse.Ruku)
                .HasConversion(new RukuNumberConverter())
                .IsRequired();
        }
    }
}
