using Mahyar.Domain.Reading;
using Mahyar.Persistence.Converters;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Mahyar.Persistence.Reading
{
    /// <summary>
    /// Mapping of the ReadingPlan aggregate (UC-21, UC-22, UC-25). ReadingGoal, its Target ReadingRange,
    /// ReadingProgress and every VerseReference are owned types in the same table (ADR-001 point 4).
    /// </summary>
    internal sealed class ReadingPlanConfiguration : IEntityTypeConfiguration<ReadingPlan>
    {
        public const string Schema = "reading";

        public void Configure(EntityTypeBuilder<ReadingPlan> builder)
        {
            builder.ToTable("ReadingPlans", Schema);

            builder.HasKey(plan => plan.Id);
            builder.Property(plan => plan.Id)
                .HasConversion(new ReadingPlanIdConverter())
                .ValueGeneratedNever();

            builder.Ignore(plan => plan.DomainEvents);

            // A plan belongs to exactly one user (UC-22, UC-25). Referenced by id only: no foreign key to
            // identity.Users, because aggregates are separate (ADR-001).
            builder.Property(plan => plan.UserId)
                .HasConversion(new UserIdConverter())
                .IsRequired();
            builder.HasIndex(plan => plan.UserId);

            builder.Property(plan => plan.StartDate)
                .IsRequired();

            builder.Property(plan => plan.Status)
                .HasConversion<int>()
                .IsRequired();

            builder.OwnsOne(plan => plan.Goal, goal =>
            {
                goal.Property(g => g.Frequency)
                    .HasConversion<int>()
                    .IsRequired();

                goal.Property(g => g.Deadline);

                goal.OwnsOne(g => g.Target, target =>
                {
                    target.OwnsOne(range => range.From, fromBuilder =>
                        ReadingVerseMapping.Configure(fromBuilder, "FromSurah", "FromVerse"));
                    target.Navigation(range => range.From).IsRequired();

                    target.OwnsOne(range => range.To, toBuilder =>
                        ReadingVerseMapping.Configure(toBuilder, "ToSurah", "ToVerse"));
                    target.Navigation(range => range.To).IsRequired();
                });
                goal.Navigation(g => g.Target).IsRequired();
            });
            builder.Navigation(plan => plan.Goal).IsRequired();

            builder.OwnsOne(plan => plan.Progress, progress =>
            {
                progress.Property(p => p.PercentageComplete)
                    .IsRequired();

                // computed from PercentageComplete, not stored
                progress.Ignore(p => p.IsComplete);

                // optional: null until the first session completes (UC-24)
                progress.OwnsOne(p => p.CurrentPosition, position =>
                    ReadingVerseMapping.Configure(position, null, null));
            });
            builder.Navigation(plan => plan.Progress).IsRequired();
        }
    }
}
