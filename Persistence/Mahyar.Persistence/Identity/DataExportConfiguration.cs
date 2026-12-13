using Mahyar.Application.Identity.PersonalData;
using Mahyar.Persistence.Converters;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Mahyar.Persistence.Identity
{
    /// <summary>Mapping of export requests and packages (UC-55).</summary>
    internal sealed class DataExportConfiguration : IEntityTypeConfiguration<DataExport>
    {
        public const string OnePendingIndex = "IX_DataExports_OnePending";

        public void Configure(EntityTypeBuilder<DataExport> builder)
        {
            builder.ToTable("DataExports", UserConfiguration.Schema);

            builder.HasKey(export => export.Id);
            builder.Property(export => export.Id).ValueGeneratedNever();

            builder.Property(export => export.UserId)
                .HasConversion(new UserIdConverter())
                .IsRequired();
            builder.HasIndex(export => export.UserId, "IX_DataExports_UserId");

            // at most one pending export per user
            builder.HasIndex(export => export.UserId, OnePendingIndex)
                .IsUnique()
                .HasFilter("[Status] = 0");

            builder.Property(export => export.Status)
                .HasConversion<int>()
                .IsRequired();

            builder.Property(export => export.RequestedAtUtc).HasConversion(new UtcDateTimeConverter());
            builder.Property(export => export.CompletedAtUtc).HasConversion(new NullableUtcDateTimeConverter());
            builder.Property(export => export.ExpiresAtUtc).HasConversion(new NullableUtcDateTimeConverter());
            builder.HasIndex(export => export.ExpiresAtUtc);
        }
    }
}
