using Mahyar.Application.Common;
using Mahyar.Application.ContentRevisions;
using Mahyar.Domain.QuranContent;

namespace Mahyar.Application.Search
{
    /// <summary>UC-53 Index Quran Content: turns approved content into search documents.</summary>
    public sealed class SearchIndexer
    {
        private readonly ISearchIndex _index;
        private readonly ISearchSources _sources;

        public SearchIndexer(ISearchIndex index, ISearchSources sources)
        {
            _index = index;
            _sources = sources;
        }

        public async Task<int> IndexQuranAsync(CancellationToken cancellationToken)
        {
            var data = await _sources.GetQuranAsync(cancellationToken);
            await _index.ReplaceSourceAsync(SearchSourceKind.Quran, Guid.Empty, data, cancellationToken);

            return data.Entries.Count;
        }

        public async Task<bool> IndexTranslationAsync(Guid id, CancellationToken cancellationToken)
        {
            var data = await _sources.GetPublishedTranslationAsync(id, cancellationToken);
            if (data is null)
                return false;

            await _index.ReplaceSourceAsync(SearchSourceKind.Translation, id, data, cancellationToken);

            return true;
        }

        public async Task<bool> IndexTafsirAsync(Guid id, CancellationToken cancellationToken)
        {
            var data = await _sources.GetPublishedTafsirAsync(id, cancellationToken);
            if (data is null)
                return false;

            await _index.ReplaceSourceAsync(SearchSourceKind.Tafsir, id, data, cancellationToken);

            return true;
        }

        public Task ApplyRevisionAsync(ContentKind kind, Guid targetId, IReadOnlyList<ContentChangeDto> changes, CancellationToken cancellationToken) =>
            _index.UpdateEntriesAsync(
                kind == ContentKind.Translation ? SearchSourceKind.Translation : SearchSourceKind.Tafsir,
                targetId,
                changes.Select(c => new SearchEntry(c.Surah, c.Verse, c.NewText)).ToList(),
                cancellationToken);

        public async Task<SearchRebuildResultDto> RebuildAsync(CancellationToken cancellationToken)
        {
            var verses = await IndexQuranAsync(cancellationToken);

            var translations = 0;
            foreach (var id in await _sources.ListPublishedTranslationIdsAsync(cancellationToken))
                translations += await IndexTranslationAsync(id, cancellationToken) ? 1 : 0;

            var tafsirs = 0;
            foreach (var id in await _sources.ListPublishedTafsirIdsAsync(cancellationToken))
                tafsirs += await IndexTafsirAsync(id, cancellationToken) ? 1 : 0;

            return new SearchRebuildResultDto(verses, translations, tafsirs);
        }
    }

    public sealed record Uc53RebuildIndexCommand;

    /// <summary>UC-53, rebuild: an administrator can rebuild the whole index (for example after the first import).</summary>
    public sealed class Uc53RebuildIndexHandler : ICommandHandler<Uc53RebuildIndexCommand, SearchRebuildResultDto>
    {
        private readonly SearchIndexer _indexer;

        public Uc53RebuildIndexHandler(SearchIndexer indexer)
        {
            _indexer = indexer;
        }

        public Task<SearchRebuildResultDto> HandleAsync(Uc53RebuildIndexCommand command, CancellationToken cancellationToken) =>
            _indexer.RebuildAsync(cancellationToken);
    }

    public sealed record Uc32SearchQuery(string? Text, SearchSourceKind? Kind, Guid? SourceId, int Offset, int Limit);

    /// <summary>UC-32 Keyword Search over the Arabic text and the published translations and tafsirs.</summary>
    public sealed class Uc32SearchHandler : IQueryHandler<Uc32SearchQuery, SearchResultDto>
    {
        public const int MaxQueryLength = 100;
        public const int MaxWords = 8;
        public const int MaxLimit = 50;
        public const int MaxOffset = 10_000;

        private readonly ISearchIndex _index;

        public Uc32SearchHandler(ISearchIndex index)
        {
            _index = index;
        }

        public Task<SearchResultDto> HandleAsync(Uc32SearchQuery query, CancellationToken cancellationToken)
        {
            if (string.IsNullOrWhiteSpace(query.Text) || query.Text.Length > MaxQueryLength)
                throw new ValidationException("search.invalid_query", $"The search text must have 1 to {MaxQueryLength} characters.");

            var words = TextNormalizer.Words(query.Text);
            if (words.Count == 0 || words.Count > MaxWords || words.Sum(w => w.Length) < 2)
                throw new ValidationException("search.invalid_query", $"Use 1 to {MaxWords} words, at least 2 letters in all.");

            if (query.Kind is not null && !Enum.IsDefined(query.Kind.Value))
                throw new ValidationException("search.invalid_kind", "The kind of content is not known.");

            if (query.Offset < 0 || query.Offset > MaxOffset || query.Limit < 1 || query.Limit > MaxLimit)
                throw new ValidationException("search.invalid_paging", $"Offset must be 0 to {MaxOffset} and limit 1 to {MaxLimit}.");

            return _index.SearchAsync(words, query.Kind, query.SourceId, query.Offset, query.Limit, cancellationToken);
        }
    }
}
