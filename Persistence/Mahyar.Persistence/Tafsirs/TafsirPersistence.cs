using Mahyar.Application.Tafsirs;
using Mahyar.Domain.QuranContent;
using Mahyar.Domain.SharedKernel;
using Mahyar.Persistence.Converters;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace Mahyar.Persistence.Tafsirs
{
    internal static class TafsirModel
    {
        public const string Schema = "quran";

        public const string SourceVersionIndex = "IX_Tafsirs_Source";
    }

    /// <summary>One verse text of a tafsir. Stored apart from the aggregate; written once, with the import.</summary>
    internal sealed class TafsirVerseRow
    {
        public TafsirId TafsirId { get; set; }

        public short Surah { get; set; }

        public short Verse { get; set; }

        public string Text { get; set; } = string.Empty;
    }

    internal sealed class TafsirConfiguration : IEntityTypeConfiguration<Tafsir>
    {
        public void Configure(EntityTypeBuilder<Tafsir> builder)
        {
            builder.ToTable("Tafsirs", TafsirModel.Schema);

            builder.HasKey(t => t.Id);
            builder.Property(t => t.Id)
                .HasConversion(new ValueConverter<TafsirId, Guid>(id => id.Value, value => new TafsirId(value)))
                .ValueGeneratedNever();

            builder.Ignore(t => t.DomainEvents);

            // two reviews or two publications at once: only the first one is saved
            builder.Property<byte[]>("RowVersion").IsRowVersion();

            builder.Property(t => t.Language).HasConversion(new LanguageConverter()).HasMaxLength(5).IsRequired();
            builder.Property(t => t.Name).HasMaxLength(Tafsir.MaxTextLength).IsRequired();
            builder.Property(t => t.Author).HasMaxLength(Tafsir.MaxTextLength).IsRequired();
            builder.Property(t => t.SourceName).HasMaxLength(Tafsir.MaxTextLength).IsRequired();
            builder.Property(t => t.SourceUrl).HasMaxLength(Tafsir.MaxTextLength).IsRequired();
            builder.Property(t => t.Version).HasMaxLength(Tafsir.MaxTextLength).IsRequired();
            builder.Property(t => t.EntryCount);
            builder.Property(t => t.Status).HasConversion<int>();
            builder.Property(t => t.SubmittedBy).HasConversion(new UserIdConverter());
            builder.Property(t => t.SubmittedAtUtc).HasConversion(new UtcDateTimeConverter());
            builder.Property(t => t.ReviewedBy).HasConversion(new UserIdConverter());
            builder.Property(t => t.ReviewedAtUtc).HasConversion(new NullableUtcDateTimeConverter());
            builder.Property(t => t.ReviewNotes).HasMaxLength(Tafsir.MaxNotesLength);
            builder.Property(t => t.PublishedAtUtc).HasConversion(new NullableUtcDateTimeConverter());

            // the same version of a source is imported once; a correction is a new version
            builder.HasIndex(t => new { t.Language, t.SourceName, t.Version }, TafsirModel.SourceVersionIndex).IsUnique();
        }
    }

    internal sealed class TafsirVerseRowConfiguration : IEntityTypeConfiguration<TafsirVerseRow>
    {
        public void Configure(EntityTypeBuilder<TafsirVerseRow> builder)
        {
            builder.ToTable("TafsirVerses", TafsirModel.Schema);

            builder.HasKey(r => new { r.TafsirId, r.Surah, r.Verse });
            builder.Property(r => r.TafsirId)
                .HasConversion(new ValueConverter<TafsirId, Guid>(id => id.Value, value => new TafsirId(value)));
            builder.Property(r => r.Text).IsRequired();

            builder.HasOne<Tafsir>()
                .WithMany()
                .HasForeignKey(r => r.TafsirId)
                .OnDelete(DeleteBehavior.Cascade);
        }
    }

    public sealed class TafsirRepository : ITafsirRepository
    {
        private readonly MahyarDbContext _context;

        public TafsirRepository(MahyarDbContext context)
        {
            _context = context;
        }

        public Task<Tafsir?> GetByIdAsync(TafsirId id, CancellationToken cancellationToken) =>
            _context.Set<Tafsir>().FirstOrDefaultAsync(t => t.Id == id, cancellationToken);

        public Task<bool> ExistsAsync(Language language, string sourceName, string version, CancellationToken cancellationToken) =>
            _context.Set<Tafsir>().AnyAsync(
                t => t.Language == language && t.SourceName == sourceName && t.Version == version, cancellationToken);

        public void Add(Tafsir tafsir) => _context.Set<Tafsir>().Add(tafsir);
    }

    public sealed class TafsirVerseStore : ITafsirVerseStore
    {
        private readonly MahyarDbContext _context;

        public TafsirVerseStore(MahyarDbContext context)
        {
            _context = context;
        }

        public void AddRange(TafsirId id, IReadOnlyList<TafsirTextDto> verses) =>
            _context.Set<TafsirVerseRow>().AddRange(verses.Select(v => new TafsirVerseRow
            {
                TafsirId = id,
                Surah = (short)v.Surah,
                Verse = (short)v.Verse,
                Text = v.Text,
            }));
    }

    public sealed class TafsirQueries : ITafsirQueries
    {
        private readonly MahyarDbContext _context;

        public TafsirQueries(MahyarDbContext context)
        {
            _context = context;
        }

        public async Task<IReadOnlyList<TafsirInfoDto>> ListPublishedAsync(CancellationToken cancellationToken)
        {
            var items = await _context.Set<Tafsir>().AsNoTracking()
                .Where(t => t.Status == TafsirStatus.Published)
                .OrderBy(t => t.Name).ThenBy(t => t.Id)
                .ToListAsync(cancellationToken);

            return items.OrderBy(t => t.Language.Code).ThenBy(t => t.Name).Select(TafsirInfoDto.From).ToList();
        }

        public async Task<IReadOnlyList<TafsirAdminDto>> ListAllAsync(CancellationToken cancellationToken)
        {
            var items = await _context.Set<Tafsir>().AsNoTracking()
                .OrderByDescending(t => t.SubmittedAtUtc).ThenBy(t => t.Id)
                .ToListAsync(cancellationToken);

            return items.Select(TafsirAdminDto.From).ToList();
        }

        public async Task<TafsirInfoDto?> GetPublishedAsync(TafsirId id, CancellationToken cancellationToken)
        {
            var tafsir = await _context.Set<Tafsir>().AsNoTracking()
                .FirstOrDefaultAsync(t => t.Id == id && t.Status == TafsirStatus.Published, cancellationToken);

            return tafsir is null ? null : TafsirInfoDto.From(tafsir);
        }

        public async Task<TafsirTextDto?> GetVerseTextAsync(
            TafsirId id, VerseReference reference, CancellationToken cancellationToken)
        {
            var surah = (short)reference.Surah.Value;
            var verse = (short)reference.Verse.Value;

            return await _context.Set<TafsirVerseRow>().AsNoTracking()
                .Where(r => r.TafsirId == id && r.Surah == surah && r.Verse == verse)
                .Select(r => new TafsirTextDto(r.Surah, r.Verse, r.Text))
                .FirstOrDefaultAsync(cancellationToken);
        }

        public async Task<IReadOnlyList<TafsirTextDto>> GetSurahTextsAsync(
            TafsirId id, SurahNumber surahNumber, CancellationToken cancellationToken)
        {
            var surah = (short)surahNumber.Value;

            return await _context.Set<TafsirVerseRow>().AsNoTracking()
                .Where(r => r.TafsirId == id && r.Surah == surah)
                .OrderBy(r => r.Verse)
                .Select(r => new TafsirTextDto(r.Surah, r.Verse, r.Text))
                .ToListAsync(cancellationToken);
        }
    }
}
