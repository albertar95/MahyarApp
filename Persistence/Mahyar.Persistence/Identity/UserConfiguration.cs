using Mahyar.Domain.Identity;
using Mahyar.Persistence.Converters;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Mahyar.Persistence.Identity
{
    internal sealed class UserConfiguration : IEntityTypeConfiguration<User>
    {
        public const string Schema = "identity";

        public void Configure(EntityTypeBuilder<User> builder)
        {
            builder.ToTable("Users", Schema);

            builder.HasKey(user => user.Id);
            builder.Property(user => user.Id)
                .HasConversion(new UserIdConverter())
                .ValueGeneratedNever();

            builder.Ignore(user => user.DomainEvents);

            builder.Property(user => user.Email)
                .HasConversion(new EmailConverter())
                .HasMaxLength(256)
                .IsUnicode(true)
                .IsRequired();
            builder.HasIndex(user => user.Email).IsUnique();

            builder.Property(user => user.TimeZone)
                .HasConversion(new TimeZoneIdConverter())
                .HasMaxLength(64)
                .IsUnicode(true)
                .IsRequired();

            builder.OwnsOne(user => user.Preferences, preferences =>
            {
                preferences.Property(p => p.Language)
                    .HasColumnName("PreferredLanguage")
                    .HasConversion(new LanguageConverter())
                    .HasMaxLength(16)
                    .IsUnicode(true)
                    .IsRequired();

                preferences.Property(p => p.Theme)
                    .HasColumnName("Theme")
                    .HasConversion<string>()
                    .HasMaxLength(16)
                    .IsUnicode(true)
                    .IsRequired();

                preferences.Property(p => p.NotificationsEnabled)
                    .HasColumnName("NotificationsEnabled")
                    .IsRequired();
            });
            builder.Navigation(user => user.Preferences).IsRequired();

            builder.HasOne(user => user.Profile)
                .WithOne()
                .HasForeignKey<UserProfile>(profile => profile.Id)
                .IsRequired()
                .OnDelete(DeleteBehavior.Cascade);
            builder.Navigation(user => user.Profile).IsRequired();
        }
    }
}
