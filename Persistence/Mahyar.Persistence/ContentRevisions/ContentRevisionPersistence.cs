using Mahyar.Application.ContentRevisions;
using Mahyar.Domain.QuranContent;
using Mahyar.Persistence.Converters;
using Mahyar.Persistence.Tafsirs;
using Mahyar.Persistence.Translations;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace Mahyar.Persistence.ContentRevisions
{
    internal static class ContentRevisionModel
    {
        public const string Schema = "quran";

        /// <summary>Only one unfinished revision per content (InReview = 1, Approved = 2).</summary>
        public const string OneActiveIndex = "IX_ContentRevisions_OneActive";
    }

    /// <summary>The old and new text of one verse of a revision. Never changed after the revision is made.</summary>
    internal sealed class ContentRevisionChangeRow
    {
        public ContentRevisionId RevisionId { get; set; }

        public short Surah { get; set; }

        public short Verse { get; set; }

        public string? OldText { get; set; }

        public string NewText { get; set; } = string.Empty;
    }

    internal sealed class ContentRevisionConfiguration : IEntityTypeConfiguration<ContentRevision>
    {
        public void Configure(EntityTypeBuilder<ContentRevision> builder)
        {
            builder.ToTable("ContentRevisions", ContentRevisionModel.Schema);

            builder.HasKey(r => r.Id);
            builder.Property(r => r.Id)
                .HasConversion(new ValueConverter<ContentRevisionId, Guid>(id => id.Value, value => new ContentRevisionId(value)))
                .ValueGeneratedNever();

            builder.Ignore(r => r.DomainEvents);
            builder.Ignore(r => r.IsActive);

            builder.Property<byte[]>("RowVersion").IsRowVersion();

            builder.Property(r => r.Kind).HasConversion<int>();
            builder.Property(r => r.TargetId);
            builder.Property(r => r.Reason).HasMaxLength(ContentRevision.MaxReasonLength).IsRequired();
            builder.Property(r => r.ChangeCount);
            builder.Property(r => r.Status).HasConversion<int>();
            builder.Property(r => r.SubmittedBy).HasConversion(new UserIdConverter());
            builder.Property(r => r.SubmittedAtUtc).HasConversion(new UtcDateTimeConverter());
            builder.Property(r => r.ReviewedBy).HasConversion(new UserIdConverter());
            builder.Property(r => r.ReviewedAtUtc).HasConversion(new NullableUtcDateTimeConverter());
            builder.Property(r => r.ReviewNotes).HasMaxLength(ContentRevision.MaxNotesLength);
            builder.Property(r => r.AppliedAtUtc).HasConversion(new NullableUtcDateTimeConverter());

            builder.HasIndex(r => new { r.Kind, r.TargetId });
            builder.HasIndex(r => new { r.Kind, r.TargetId }, ContentRevisionModel.OneActiveIndex)
                .IsUnique()
                .HasFilter("[Status] IN (1, 2)");
        }
    }

    internal sealed class ContentRevisionChangeRowConfiguration : IEntityTypeConfiguration<ContentRevisionChangeRow>
    {
        public void Configure(EntityTypeBuilder<ContentRevisionChangeRow> builder)
        {
            builder.ToTable("ContentRevisionChanges", ContentRevisionModel.Schema);

            builder.HasKey(r => new { r.RevisionId, r.Surah, r.Verse });
            builder.Property(r => r.RevisionId)
                .HasConversion(new ValueConverter<ContentRevisionId, Guid>(id => id.Value, value => new ContentRevisionId(value)));
            builder.Property(r => r.NewText).IsRequired();

            builder.HasOne<ContentRevision>()
                .WithMany()
                .HasForeignKey(r => r.RevisionId)
                .OnDelete(DeleteBehavior.Cascade);
        }
    }

    public sealed class ContentRevisionRepository : IContentRevisionRepository
    {
        private readonly MahyarDbContext _context;

        public ContentRevisionRepository(MahyarDbContext context)
        {
            _context = context;
        }

        public Task<ContentRevision?> GetByIdAsync(ContentRevisionId id, CancellationToken cancellationToken) =>
            _context.Set<ContentRevision>().FirstOrDefaultAsync(r => r.Id == id, cancellationToken);

        public Task<bool> HasActiveAsync(ContentKind kind, Guid targetId, CancellationToken cancellationToken) =>
            _context.Set<ContentRevision>().AnyAsync(
                r => r.Kind == kind && r.TargetId == targetId
                    && (r.Status == ContentRevisionStatus.InReview || r.Status == ContentRevisionStatus.Approved),
                cancellationToken);

        public void Add(ContentRevision revision) => _context.Set<ContentRevision>().Add(revision);
    }

    public sealed class ContentTexts : IContentTexts
    {
        private readonly MahyarDbContext _context;

        public ContentTexts(MahyarDbContext context)
        {
            _context = context;
        }

        public Task<bool> IsPublishedAsync(ContentKind kind, Guid targetId, CancellationToken cancellationToken)
        {
            if (kind == ContentKind.Translation)
            {
                var translationId = new TranslationId(targetId);

                return _context.Set<Translation>().AnyAsync(
                    t => t.Id == translationId && t.Status == TranslationStatus.Published, cancellationToken);
            }

            var tafsirId = new TafsirId(targetId);

            return _context.Set<Tafsir>().AnyAsync(
                t => t.Id == tafsirId && t.Status == TafsirStatus.Published, cancellationToken);
        }

        public async Task<IReadOnlyDictionary<(int Surah, int Verse), string>> GetTextsAsync(
            ContentKind kind, Guid targetId, IReadOnlyCollection<(int Surah, int Verse)> verses, CancellationToken cancellationToken)
        {
            var rows = await LoadAsync(kind, targetId, verses, tracked: false, cancellationToken);

            return rows.ToDictionary(r => (r.Surah, r.Verse), r => r.Text);
        }

        public void AddChanges(ContentRevisionId revisionId, IReadOnlyList<ContentChangeDto> changes) =>
            _context.Set<ContentRevisionChangeRow>().AddRange(changes.Select(c => new ContentRevisionChangeRow
            {
                RevisionId = revisionId,
                Surah = (short)c.Surah,
                Verse = (short)c.Verse,
                OldText = c.OldText,
                NewText = c.NewText,
            }));

        public async Task<IReadOnlyList<ContentChangeDto>> GetChangesAsync(
            ContentRevisionId revisionId, CancellationToken cancellationToken) =>
            await _context.Set<ContentRevisionChangeRow>().AsNoTracking()
                .Where(r => r.RevisionId == revisionId)
                .OrderBy(r => r.Surah).ThenBy(r => r.Verse)
                .Select(r => new ContentChangeDto(r.Surah, r.Verse, r.OldText, r.NewText))
                .ToListAsync(cancellationToken);

        public async Task ReplaceTextsAsync(
            ContentKind kind, Guid targetId, IReadOnlyList<ContentChangeDto> changes, CancellationToken cancellationToken)
        {
            var keys = changes.Select(c => (c.Surah, c.Verse)).ToList();
            var rows = await LoadAsync(kind, targetId, keys, tracked: true, cancellationToken);
            var byKey = rows.ToDictionary(r => (r.Surah, r.Verse));

            foreach (var change in changes)
            {
                if (!byKey.TryGetValue((change.Surah, change.Verse), out var row))
                    throw new Application.Common.ConflictException("revision.stale", "The verse no longer exists.");

                // the text must still be the one that was reviewed against
                if (row.Text != change.OldText)
                    throw new Application.Common.ConflictException("revision.stale", "The published text changed after the revision was made.");

                row.Text = change.NewText;
            }
        }

        private async Task<List<VerseText>> LoadAsync(
            ContentKind kind, Guid targetId, IReadOnlyCollection<(int Surah, int Verse)> verses, bool tracked, CancellationToken cancellationToken)
        {
            var surahs = verses.Select(v => (short)v.Surah).Distinct().ToList();
            var wanted = verses.ToHashSet();
            var verseNumbers = verses.Select(v => (short)v.Verse).Distinct().ToList();
            var result = new List<VerseText>();

            if (kind == ContentKind.Translation)
            {
                var id = new TranslationId(targetId);
                var query = _context.Set<TranslationVerseRow>().Where(r => r.TranslationId == id && surahs.Contains(r.Surah) && verseNumbers.Contains(r.Verse));
                var rows = await (tracked ? query : query.AsNoTracking()).ToListAsync(cancellationToken);
                result.AddRange(rows.Where(r => wanted.Contains((r.Surah, r.Verse))).Select(r => new VerseText(r.Surah, r.Verse, () => r.Text, t => r.Text = t)));
            }
            else
            {
                var id = new TafsirId(targetId);
                var query = _context.Set<TafsirVerseRow>().Where(r => r.TafsirId == id && surahs.Contains(r.Surah) && verseNumbers.Contains(r.Verse));
                var rows = await (tracked ? query : query.AsNoTracking()).ToListAsync(cancellationToken);
                result.AddRange(rows.Where(r => wanted.Contains((r.Surah, r.Verse))).Select(r => new VerseText(r.Surah, r.Verse, () => r.Text, t => r.Text = t)));
            }

            return result;
        }

        /// <summary>One verse text of either kind, so that reading and writing are written once.</summary>
        private sealed class VerseText
        {
            private readonly Func<string> _get;
            private readonly Action<string> _set;

            public VerseText(short surah, short verse, Func<string> get, Action<string> set)
            {
                Surah = surah;
                Verse = verse;
                _get = get;
                _set = set;
            }

            public int Surah { get; }

            public int Verse { get; }

            public string Text
            {
                get => _get();
                set => _set(value);
            }
        }
    }

    public sealed class ContentRevisionQueries : IContentRevisionQueries
    {
        private readonly MahyarDbContext _context;

        public ContentRevisionQueries(MahyarDbContext context)
        {
            _context = context;
        }

        public async Task<IReadOnlyList<ContentRevisionDto>> ListAsync(
            ContentKind? kind, Guid? targetId, CancellationToken cancellationToken)
        {
            var query = _context.Set<ContentRevision>().AsNoTracking();
            if (kind is not null)
                query = query.Where(r => r.Kind == kind);
            if (targetId is not null)
                query = query.Where(r => r.TargetId == targetId);

            var items = await query.OrderByDescending(r => r.SubmittedAtUtc).ThenBy(r => r.Id).Take(200).ToListAsync(cancellationToken);

            return items.Select(ContentRevisionDto.From).ToList();
        }
    }
}
