using Mahyar.Domain.Identity;
using Mahyar.Domain.SharedKernel;
using Mahyar.Persistence.Converters;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Mahyar.Persistence.Identity
{
    internal sealed class UserProfileConfiguration : IEntityTypeConfiguration<UserProfile>
    {
        public void Configure(EntityTypeBuilder<UserProfile> builder)
        {
            builder.ToTable("UserProfiles", UserConfiguration.Schema);

            // The profile shares its owner's id: the key column is UserId and is also the foreign key to Users.Id.
            builder.HasKey(profile => profile.Id);
            builder.Property(profile => profile.Id)
                .HasColumnName("UserId")
                .HasConversion(new UserIdConverter())
                .ValueGeneratedNever();

            builder.Ignore(profile => profile.DomainEvents);

            builder.Property(profile => profile.DisplayName)
                .HasConversion(new DisplayNameConverter())
                .HasMaxLength(DisplayName.MaxLength)
                .IsUnicode(true)
                .IsRequired();

            builder.Property(profile => profile.Bio)
                .HasColumnType("nvarchar(max)")
                .IsRequired(false);

            builder.Property(profile => profile.AvatarUrl)
                .HasMaxLength(2048)
                .IsUnicode(true)
                .IsRequired(false);
        }
    }
}
