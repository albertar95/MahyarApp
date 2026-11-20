using Mahyar.Domain.Reading;
using Mahyar.Persistence.Converters;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace Mahyar.Persistence.Reading
{
    /// <summary>Mapping of the ReadingSession aggregate (UC-23, UC-24). LastPosition is an optional owned VerseReference.</summary>
    internal sealed class ReadingSessionConfiguration : IEntityTypeConfiguration<ReadingSession>
    {
        public void Configure(EntityTypeBuilder<ReadingSession> builder)
        {
            builder.ToTable("ReadingSessions", ReadingPlanConfiguration.Schema);

            builder.HasKey(session => session.Id);
            builder.Property(session => session.Id)
                .HasConversion(new ReadingSessionIdConverter())
                .ValueGeneratedNever();

            builder.Ignore(session => session.DomainEvents);

            // computed from StartedAtUtc and CompletedAtUtc, not stored
            builder.Ignore(session => session.Duration);

            // A session belongs to exactly one user (UC-23, UC-24). No foreign keys: the user and the plan
            // are separate aggregates referenced by id (ADR-001).
            builder.Property(session => session.UserId)
                .HasConversion(new UserIdConverter())
                .IsRequired();
            builder.HasIndex(session => session.UserId);

            // optional link to a plan (UC-23)
            builder.Property(session => session.ReadingPlanId)
                .HasConversion(new ReadingPlanIdConverter());
            builder.HasIndex(session => session.ReadingPlanId);

            builder.Property(session => session.Status)
                .HasConversion<int>()
                .IsRequired();

            // SQL Server returns DateTimeKind.Unspecified; the domain stores UTC times, so reads are marked Utc (F42).
            builder.Property(session => session.StartedAtUtc)
                .HasConversion(new UtcDateTimeConverter())
                .IsRequired();

            builder.Property(session => session.CompletedAtUtc)
                .HasConversion(new NullableUtcDateTimeConverter());

            // optional: set when the session completes (UC-24)
            builder.OwnsOne(session => session.LastPosition, position =>
                ReadingVerseMapping.Configure(position, null, null));
        }

        /// <summary>Writes the value unchanged and reads it back as DateTimeKind.Utc (F42).</summary>
        private sealed class UtcDateTimeConverter : ValueConverter<DateTime, DateTime>
        {
            public UtcDateTimeConverter()
                : base(
                    value => value,
                    value => DateTime.SpecifyKind(value, DateTimeKind.Utc))
            {
            }
        }

        /// <summary>Nullable variant of UtcDateTimeConverter: null stays null (F42).</summary>
        private sealed class NullableUtcDateTimeConverter : ValueConverter<DateTime?, DateTime?>
        {
            public NullableUtcDateTimeConverter()
                : base(
                    value => value,
                    value => value.HasValue
                        ? DateTime.SpecifyKind(value.Value, DateTimeKind.Utc)
                        : (DateTime?)null)
            {
            }
        }
    }
}
