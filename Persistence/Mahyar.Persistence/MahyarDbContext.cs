using Mahyar.Domain.Identity;
using Microsoft.EntityFrameworkCore;

namespace Mahyar.Persistence
{
    /// <summary>
    /// The single EF Core context for all domain aggregates (ADR-001).
    /// Mapping lives in IEntityTypeConfiguration classes of this assembly.
    /// </summary>
    public sealed class MahyarDbContext : DbContext
    {
        public MahyarDbContext(DbContextOptions<MahyarDbContext> options)
            : base(options)
        {
        }

        public DbSet<User> Users => Set<User>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.ApplyConfigurationsFromAssembly(typeof(MahyarDbContext).Assembly);
        }
    }
}
