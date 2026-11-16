using Mahyar.Infrastructure.Identity.RefreshTokens;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace Mahyar.Infrastructure.Identity
{
    public sealed class MahyarIdentityDbContext : IdentityDbContext<MahyarAccount, IdentityRole<Guid>, Guid>
    {
        public MahyarIdentityDbContext(DbContextOptions<MahyarIdentityDbContext> options)
            : base(options)
        {
        }

        public DbSet<RefreshTokenRecord> RefreshTokens => Set<RefreshTokenRecord>();

        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);

            builder.HasDefaultSchema("auth");

            builder.Entity<MahyarAccount>()
                .HasIndex(account => account.DomainUserId)
                .IsUnique();

            // refresh tokens (ADR-002 point 5, F53): only hashes are stored
            builder.Entity<RefreshTokenRecord>(entity =>
            {
                entity.ToTable("RefreshTokens");
                entity.HasKey(token => token.Id);
                entity.Property(token => token.Id).ValueGeneratedNever();
                entity.Property(token => token.TokenHash)
                    .IsRequired()
                    .HasMaxLength(64)
                    .IsFixedLength()
                    .IsUnicode(false);
                entity.Property(token => token.ConcurrencyStamp).IsConcurrencyToken();
                entity.HasIndex(token => token.TokenHash).IsUnique();
                entity.HasIndex(token => token.AccountId);
                entity.HasOne<MahyarAccount>()
                    .WithMany()
                    .HasForeignKey(token => token.AccountId)
                    .OnDelete(DeleteBehavior.Cascade);
            });
        }
    }
}
