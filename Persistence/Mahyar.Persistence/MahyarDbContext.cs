using Mahyar.Application.Identity.PersonalData;
using Mahyar.Application.QuranContent;
using Mahyar.Domain.Identity;
using Mahyar.Domain.QuranContent;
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

        public DbSet<DataExport> DataExports => Set<DataExport>();

        public DbSet<Surah> Surahs => Set<Surah>();

        public DbSet<QuranImportRecord> QuranImportRecords => Set<QuranImportRecord>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.ApplyConfigurationsFromAssembly(typeof(MahyarDbContext).Assembly);
        }
    }
}
