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

        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);

            builder.HasDefaultSchema("auth");

            builder.Entity<MahyarAccount>()
                .HasIndex(account => account.DomainUserId)
                .IsUnique();
        }
    }
}
