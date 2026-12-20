using Mahyar.Application.Translations;
using Mahyar.Domain.QuranContent;
using Mahyar.Domain.SharedKernel;
using Mahyar.Persistence.Converters;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace Mahyar.Persistence.Translations
{
    internal static class TranslationModel
    {
        public const string Schema = "quran";

        public const string SourceVersionIndex = "IX_Translations_Source";
    }

    /// <summary>One verse text of a translation. Stored apart from the aggregate; written once, with the import.</summary>
    internal sealed class TranslationVerseRow
    {
        public TranslationId TranslationId { get; set; }

        public short Surah { get; set; }

        public short Verse { get; set; }

        public string Text { get; set; } = string.Empty;

        public string? Footnotes { get; set; }
    }

    internal sealed class TranslationConfiguration : IEntityTypeConfiguration<Translation>
    {
        public void Configure(EntityTypeBuilder<Translation> builder)
        {
            builder.ToTable("Translations", TranslationModel.Schema);

            builder.HasKey(t => t.Id);
            builder.Property(t => t.Id)
                .HasConversion(new ValueConverter<TranslationId, Guid>(id => id.Value, value => new TranslationId(value)))
                .ValueGeneratedNever();

            builder.Ignore(t => t.DomainEvents);

            // two reviews or two publications at once: only the first one is saved
            builder.Property<byte[]>("RowVersion").IsRowVersion();

            builder.Property(t => t.Language).HasConversion(new LanguageConverter()).HasMaxLength(5).IsRequired();
            builder.Property(t => t.Name).HasMaxLength(Translation.MaxTextLength).IsRequired();
            builder.Property(t => t.Publisher).HasMaxLength(Translation.MaxTextLength).IsRequired();
            builder.Property(t => t.SourceName).HasMaxLength(Translation.MaxTextLength).IsRequired();
            builder.Property(t => t.SourceUrl).HasMaxLength(Translation.MaxTextLength).IsRequired();
            builder.Property(t => t.Version).HasMaxLength(Translation.MaxTextLength).IsRequired();
            builder.Property(t => t.VerseCount);
            builder.Property(t => t.Status).HasConversion<int>();
            builder.Property(t => t.SubmittedBy).HasConversion(new UserIdConverter());
            builder.Property(t => t.SubmittedAtUtc).HasConversion(new UtcDateTimeConverter());
            builder.Property(t => t.ReviewedBy).HasConversion(new UserIdConverter());
            builder.Property(t => t.ReviewedAtUtc).HasConversion(new NullableUtcDateTimeConverter());
            builder.Property(t => t.ReviewNotes).HasMaxLength(Translation.MaxNotesLength);
            builder.Property(t => t.PublishedAtUtc).HasConversion(new NullableUtcDateTimeConverter());

            // the same version of a source is imported once; a correction is a new version
            builder.HasIndex(t => new { t.Language, t.SourceName, t.Version }, TranslationModel.SourceVersionIndex).IsUnique();
        }
    }

    internal sealed class TranslationVerseRowConfiguration : IEntityTypeConfiguration<TranslationVerseRow>
    {
        public void Configure(EntityTypeBuilder<TranslationVerseRow> builder)
        {
            builder.ToTable("TranslationVerses", TranslationModel.Schema);

            builder.HasKey(r => new { r.TranslationId, r.Surah, r.Verse });
            builder.Property(r => r.TranslationId)
                .HasConversion(new ValueConverter<TranslationId, Guid>(id => id.Value, value => new TranslationId(value)));
            builder.Property(r => r.Text).IsRequired();
            builder.Property(r => r.Footnotes);

            builder.HasOne<Translation>()
                .WithMany()
                .HasForeignKey(r => r.TranslationId)
                .OnDelete(DeleteBehavior.Cascade);
        }
    }

    public sealed class TranslationRepository : ITranslationRepository
    {
        private readonly MahyarDbContext _context;

        public TranslationRepository(MahyarDbContext context)
        {
            _context = context;
        }

        public Task<Translation?> GetByIdAsync(TranslationId id, CancellationToken cancellationToken) =>
            _context.Set<Translation>().FirstOrDefaultAsync(t => t.Id == id, cancellationToken);

        public Task<bool> ExistsAsync(Language language, string sourceName, string version, CancellationToken cancellationToken) =>
            _context.Set<Translation>().AnyAsync(
                t => t.Language == language && t.SourceName == sourceName && t.Version == version, cancellationToken);

        public void Add(Translation translation) => _context.Set<Translation>().Add(translation);
    }

    public sealed class TranslationVerseStore : ITranslationVerseStore
    {
        private readonly MahyarDbContext _context;

        public TranslationVerseStore(MahyarDbContext context)
        {
            _context = context;
        }

        public void AddRange(TranslationId id, IReadOnlyList<TranslationTextDto> verses) =>
            _context.Set<TranslationVerseRow>().AddRange(verses.Select(v => new TranslationVerseRow
            {
                TranslationId = id,
                Surah = (short)v.Surah,
                Verse = (short)v.Verse,
                Text = v.Text,
                Footnotes = v.Footnotes,
            }));
    }

    public sealed class TranslationQueries : ITranslationQueries
    {
        private readonly MahyarDbContext _context;

        public TranslationQueries(MahyarDbContext context)
        {
            _context = context;
        }

        public async Task<IReadOnlyList<TranslationInfoDto>> ListPublishedAsync(CancellationToken cancellationToken)
        {
            var items = await _context.Set<Translation>().AsNoTracking()
                .Where(t => t.Status == TranslationStatus.Published)
                .OrderBy(t => t.Name).ThenBy(t => t.Id)
                .ToListAsync(cancellationToken);

            return items.OrderBy(t => t.Language.Code).ThenBy(t => t.Name).Select(TranslationInfoDto.From).ToList();
        }

        public async Task<IReadOnlyList<TranslationAdminDto>> ListAllAsync(CancellationToken cancellationToken)
        {
            var items = await _context.Set<Translation>().AsNoTracking()
                .OrderByDescending(t => t.SubmittedAtUtc).ThenBy(t => t.Id)
                .ToListAsync(cancellationToken);

            return items.Select(TranslationAdminDto.From).ToList();
        }

        public async Task<TranslationInfoDto?> GetPublishedAsync(TranslationId id, CancellationToken cancellationToken)
        {
            var translation = await _context.Set<Translation>().AsNoTracking()
                .FirstOrDefaultAsync(t => t.Id == id && t.Status == TranslationStatus.Published, cancellationToken);

            return translation is null ? null : TranslationInfoDto.From(translation);
        }

        public async Task<TranslationTextDto?> GetVerseTextAsync(
            TranslationId id, VerseReference reference, CancellationToken cancellationToken)
        {
            var surah = (short)reference.Surah.Value;
            var verse = (short)reference.Verse.Value;

            return await _context.Set<TranslationVerseRow>().AsNoTracking()
                .Where(r => r.TranslationId == id && r.Surah == surah && r.Verse == verse)
                .Select(r => new TranslationTextDto(r.Surah, r.Verse, r.Text, r.Footnotes))
                .FirstOrDefaultAsync(cancellationToken);
        }

        public async Task<IReadOnlyList<TranslationTextDto>> GetSurahTextsAsync(
            TranslationId id, SurahNumber surahNumber, CancellationToken cancellationToken)
        {
            var surah = (short)surahNumber.Value;

            return await _context.Set<TranslationVerseRow>().AsNoTracking()
                .Where(r => r.TranslationId == id && r.Surah == surah)
                .OrderBy(r => r.Verse)
                .Select(r => new TranslationTextDto(r.Surah, r.Verse, r.Text, r.Footnotes))
                .ToListAsync(cancellationToken);
        }
    }
}
