using Mahyar.Application.Recitations;
using Mahyar.Domain.Recitations;
using Mahyar.Persistence.Converters;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace Mahyar.Persistence.Recitations
{
    internal static class RecitationModel
    {
        public const string Schema = "quran";

        public const string SourceIndex = "IX_Recitations_Source";
    }

    /// <summary>Mapping of the Recitation aggregate (UC-09). Only where the audio is; no audio is stored (OD8).</summary>
    internal sealed class RecitationConfiguration : IEntityTypeConfiguration<Recitation>
    {
        public void Configure(EntityTypeBuilder<Recitation> builder)
        {
            builder.ToTable("Recitations", RecitationModel.Schema);

            builder.HasKey(r => r.Id);
            builder.Property(r => r.Id)
                .HasConversion(new ValueConverter<RecitationId, Guid>(id => id.Value, value => new RecitationId(value)))
                .ValueGeneratedNever();

            builder.Ignore(r => r.DomainEvents);
            builder.Property<byte[]>("RowVersion").IsRowVersion();

            builder.Property(r => r.ReciterName).HasMaxLength(Recitation.MaxNameLength).IsRequired();
            builder.Property(r => r.UrlTemplate).HasMaxLength(Recitation.MaxUrlLength).IsRequired();
            builder.Property(r => r.SourceName).HasMaxLength(Recitation.MaxNameLength).IsRequired();
            builder.Property(r => r.SourceUrl).HasMaxLength(Recitation.MaxUrlLength).IsRequired();
            builder.Property(r => r.LicenceNote).HasMaxLength(Recitation.MaxLicenceLength).IsRequired();
            builder.Property(r => r.IsActive);
            builder.Property(r => r.CreatedAtUtc).HasConversion(new UtcDateTimeConverter());

            builder.HasIndex(r => new { r.ReciterName, r.SourceName }, RecitationModel.SourceIndex).IsUnique();
        }
    }

    public sealed class RecitationRepository : IRecitationRepository
    {
        private readonly MahyarDbContext _context;

        public RecitationRepository(MahyarDbContext context)
        {
            _context = context;
        }

        public Task<Recitation?> GetByIdAsync(RecitationId id, CancellationToken cancellationToken) =>
            _context.Set<Recitation>().FirstOrDefaultAsync(r => r.Id == id, cancellationToken);

        public Task<bool> ExistsAsync(string reciterName, string sourceName, CancellationToken cancellationToken) =>
            _context.Set<Recitation>().AnyAsync(r => r.ReciterName == reciterName && r.SourceName == sourceName, cancellationToken);

        public void Add(Recitation recitation) => _context.Set<Recitation>().Add(recitation);
    }

    public sealed class RecitationQueries : IRecitationQueries
    {
        private readonly MahyarDbContext _context;

        public RecitationQueries(MahyarDbContext context)
        {
            _context = context;
        }

        public async Task<IReadOnlyList<RecitationDto>> ListAsync(bool includeInactive, CancellationToken cancellationToken)
        {
            var query = _context.Set<Recitation>().AsNoTracking();
            if (!includeInactive)
                query = query.Where(r => r.IsActive);

            var items = await query.OrderBy(r => r.ReciterName).ThenBy(r => r.SourceName).ToListAsync(cancellationToken);

            return items.Select(RecitationDto.From).ToList();
        }
    }
}
