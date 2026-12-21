using Mahyar.Application.Search;
using Mahyar.Domain.QuranContent;
using Mahyar.Persistence.Tafsirs;
using Mahyar.Persistence.Translations;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Mahyar.Persistence.Search
{
    internal static class SearchModel
    {
        public const string Schema = "quran";

        public const string Table = "SearchDocuments";

        public const string FullTextCatalog = "MahyarSearch";
    }

    /// <summary>
    /// One verse text of the Quran, a translation or a tafsir, with the normalised text that is searched (ADR-005).
    /// Documents are made from approved content only and can always be rebuilt from it.
    /// </summary>
    internal sealed class SearchDocument
    {
        public int Id { get; set; }

        public int Kind { get; set; }

        /// <summary>The translation or tafsir; Guid.Empty for the Quran.</summary>
        public Guid SourceId { get; set; }

        public string? SourceName { get; set; }

        public short Surah { get; set; }

        public short Verse { get; set; }

        public string Text { get; set; } = string.Empty;

        public string NormalizedText { get; set; } = string.Empty;
    }

    internal sealed class SearchDocumentConfiguration : IEntityTypeConfiguration<SearchDocument>
    {
        public void Configure(EntityTypeBuilder<SearchDocument> builder)
        {
            builder.ToTable(SearchModel.Table, SearchModel.Schema);

            builder.HasKey(d => d.Id);
            builder.Property(d => d.Id).ValueGeneratedOnAdd();
            builder.Property(d => d.SourceName).HasMaxLength(200);
            builder.Property(d => d.Text).IsRequired();
            builder.Property(d => d.NormalizedText).IsRequired();

            builder.HasIndex(d => new { d.Kind, d.SourceId, d.Surah, d.Verse }).IsUnique();
            builder.HasIndex(d => new { d.Surah, d.Verse });
        }
    }

    public sealed class SearchIndex : ISearchIndex
    {
        private readonly MahyarDbContext _context;

        public SearchIndex(MahyarDbContext context)
        {
            _context = context;
        }

        public async Task ReplaceSourceAsync(
            SearchSourceKind kind, Guid sourceId, SearchSourceData data, CancellationToken cancellationToken)
        {
            var kindValue = (int)kind;
            var documents = data.Entries.Select(e => Create(kindValue, sourceId, data.Name, e)).ToList();

            try
            {
                await using var transaction = await _context.Database.BeginTransactionAsync(cancellationToken);

                await _context.Set<SearchDocument>()
                    .Where(d => d.Kind == kindValue && d.SourceId == sourceId)
                    .ExecuteDeleteAsync(cancellationToken);

                _context.Set<SearchDocument>().AddRange(documents);
                await _context.SaveChangesAsync(cancellationToken);
                await transaction.CommitAsync(cancellationToken);
            }
            finally
            {
                // after a failure the documents must not stay in the tracker and be saved with something else
                Detach();
            }
        }

        public async Task UpdateEntriesAsync(
            SearchSourceKind kind, Guid sourceId, IReadOnlyList<SearchEntry> entries, CancellationToken cancellationToken)
        {
            var kindValue = (int)kind;
            var surahs = entries.Select(e => (short)e.Surah).Distinct().ToList();

            try
            {
                var documents = await _context.Set<SearchDocument>()
                    .Where(d => d.Kind == kindValue && d.SourceId == sourceId && surahs.Contains(d.Surah))
                    .ToListAsync(cancellationToken);
                var byKey = documents.ToDictionary(d => (d.Surah, d.Verse));

                foreach (var entry in entries)
                {
                    if (byKey.TryGetValue(((short)entry.Surah, (short)entry.Verse), out var document))
                    {
                        document.Text = entry.Text;
                        document.NormalizedText = TextNormalizer.Normalize(entry.Text);
                    }
                }

                await _context.SaveChangesAsync(cancellationToken);
            }
            finally
            {
                Detach();
            }
        }

        public async Task<SearchResultDto> SearchAsync(
            IReadOnlyList<string> words, SearchSourceKind? kind, Guid? sourceId, int offset, int limit, CancellationToken cancellationToken)
        {
            IQueryable<SearchDocument> query;

            if (await HasFullTextIndexAsync(cancellationToken))
            {
                // every word is a prefix, all words must be present; words hold only letters and digits
                var expression = string.Join(" AND ", words.Select(w => $"\"{w}*\""));
                query = _context.Set<SearchDocument>()
                    .FromSqlInterpolated($"SELECT * FROM [quran].[SearchDocuments] WHERE CONTAINS([NormalizedText], {expression})");
            }
            else
            {
                // without Full-Text installed: the same prefix meaning with LIKE (slower, fine for this amount of text)
                query = _context.Set<SearchDocument>();
                foreach (var word in words)
                {
                    // same meaning as the Full-Text path: the word, or a word that starts with it
                    var start = word + "%";
                    var inside = "% " + word + "%";
                    query = query.Where(d => EF.Functions.Like(d.NormalizedText, start) || EF.Functions.Like(d.NormalizedText, inside));
                }
            }

            if (kind is not null)
            {
                var kindValue = (int)kind.Value;
                query = query.Where(d => d.Kind == kindValue);
            }

            if (sourceId is not null)
                query = query.Where(d => d.SourceId == sourceId.Value);

            List<SearchDocument> rows;
            try
            {
                rows = await query.AsNoTracking()
                    .OrderBy(d => d.Surah).ThenBy(d => d.Verse).ThenBy(d => d.Kind).ThenBy(d => d.Id)
                    .Skip(offset).Take(limit + 1)
                    .ToListAsync(cancellationToken);
            }
            catch (Microsoft.Data.SqlClient.SqlException exception) when (exception.Number is 7619 or 7630 or 7637 or 7691)
            {
                // the query holds only noise words or cannot be used by Full-Text: nothing is found
                return new SearchResultDto(new List<SearchHitDto>(), null);
            }

            var items = rows.Take(limit)
                .Select(d => new SearchHitDto(
                    (SearchSourceKind)d.Kind, d.Kind == (int)SearchSourceKind.Quran ? null : d.SourceId, d.SourceName, d.Surah, d.Verse, d.Text))
                .ToList();

            return new SearchResultDto(items, rows.Count > limit ? offset + limit : null);
        }

        // needs no special permission; true when Full-Text is installed and the column is indexed
        private async Task<bool> HasFullTextIndexAsync(CancellationToken cancellationToken) =>
            (await _context.Database
                .SqlQuery<int>($"SELECT CASE WHEN FULLTEXTSERVICEPROPERTY('IsFullTextInstalled') = 1 AND COLUMNPROPERTY(OBJECT_ID(N'[quran].[SearchDocuments]'), 'NormalizedText', 'IsFulltextIndexed') = 1 THEN 1 ELSE 0 END AS [Value]")
                .ToListAsync(cancellationToken)).FirstOrDefault() == 1;

        // the documents are saved at once and not needed again (the Quran alone has 6236)
        private void Detach()
        {
            foreach (var entry in _context.ChangeTracker.Entries<SearchDocument>().ToList())
                entry.State = EntityState.Detached;
        }

        private static SearchDocument Create(int kind, Guid sourceId, string? name, SearchEntry entry) => new()
        {
            Kind = kind,
            SourceId = sourceId,
            SourceName = name,
            Surah = (short)entry.Surah,
            Verse = (short)entry.Verse,
            Text = entry.Text,
            NormalizedText = TextNormalizer.Normalize(entry.Text),
        };
    }

    public sealed class SearchSources : ISearchSources
    {
        private readonly MahyarDbContext _context;

        public SearchSources(MahyarDbContext context)
        {
            _context = context;
        }

        public async Task<SearchSourceData> GetQuranAsync(CancellationToken cancellationToken)
        {
            var verses = await _context.Set<Verse>().AsNoTracking().ToListAsync(cancellationToken);

            return new SearchSourceData(
                null, verses.Select(v => new SearchEntry(v.Id.Surah.Value, v.Id.Verse.Value, v.ArabicText)).ToList());
        }

        public async Task<SearchSourceData?> GetPublishedTranslationAsync(Guid id, CancellationToken cancellationToken)
        {
            var translationId = new TranslationId(id);
            var translation = await _context.Set<Translation>().AsNoTracking()
                .FirstOrDefaultAsync(t => t.Id == translationId && t.Status == TranslationStatus.Published, cancellationToken);
            if (translation is null)
                return null;

            var rows = await _context.Set<TranslationVerseRow>().AsNoTracking()
                .Where(r => r.TranslationId == translationId)
                .Select(r => new SearchEntry(r.Surah, r.Verse, r.Text))
                .ToListAsync(cancellationToken);

            return new SearchSourceData(translation.Name, rows);
        }

        public async Task<SearchSourceData?> GetPublishedTafsirAsync(Guid id, CancellationToken cancellationToken)
        {
            var tafsirId = new TafsirId(id);
            var tafsir = await _context.Set<Tafsir>().AsNoTracking()
                .FirstOrDefaultAsync(t => t.Id == tafsirId && t.Status == TafsirStatus.Published, cancellationToken);
            if (tafsir is null)
                return null;

            var rows = await _context.Set<TafsirVerseRow>().AsNoTracking()
                .Where(r => r.TafsirId == tafsirId)
                .Select(r => new SearchEntry(r.Surah, r.Verse, r.Text))
                .ToListAsync(cancellationToken);

            return new SearchSourceData(tafsir.Name, rows);
        }

        public async Task<IReadOnlyList<Guid>> ListPublishedTranslationIdsAsync(CancellationToken cancellationToken) =>
            (await _context.Set<Translation>().AsNoTracking()
                .Where(t => t.Status == TranslationStatus.Published).Select(t => t.Id).ToListAsync(cancellationToken))
            .Select(id => id.Value).ToList();

        public async Task<IReadOnlyList<Guid>> ListPublishedTafsirIdsAsync(CancellationToken cancellationToken) =>
            (await _context.Set<Tafsir>().AsNoTracking()
                .Where(t => t.Status == TafsirStatus.Published).Select(t => t.Id).ToListAsync(cancellationToken))
            .Select(id => id.Value).ToList();
    }
}
