using Mahyar.Application.QuranContent;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Mahyar.Persistence.QuranContent
{
    internal sealed class QuranImportRecordConfiguration : IEntityTypeConfiguration<QuranImportRecord>
    {
        public void Configure(EntityTypeBuilder<QuranImportRecord> builder)
        {
            builder.ToTable("ImportRecords", SurahConfiguration.Schema);

            builder.HasKey(record => record.Id);
            builder.Property(record => record.Id)
                .ValueGeneratedNever();

            builder.Property(record => record.Source)
                .HasMaxLength(200)
                .IsUnicode(true)
                .IsRequired();

            builder.Property(record => record.Version)
                .HasMaxLength(50)
                .IsUnicode(true)
                .IsRequired();

            // A SHA-256 hex digest is 64 characters; stored as nvarchar(64) (ADR-001 point 10: text columns are Unicode).
            builder.Property(record => record.Checksum)
                .HasMaxLength(64)
                .IsUnicode(true)
                .IsRequired();

            builder.Property(record => record.SurahCount)
                .IsRequired();

            builder.Property(record => record.VerseCount)
                .IsRequired();

            builder.Property(record => record.ImportedAtUtc)
                .HasColumnType("datetime2")
                .IsRequired();
        }
    }
}
