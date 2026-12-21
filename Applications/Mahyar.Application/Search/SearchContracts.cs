namespace Mahyar.Application.Search
{
    public enum SearchSourceKind
    {
        Quran = 1,
        Translation = 2,
        Tafsir = 3,
    }

    /// <summary>One verse text to index (the original text; the index normalises it).</summary>
    public sealed record SearchEntry(int Surah, int Verse, string Text);

    /// <summary>All texts of one source (the Quran, one translation or one tafsir) with the name to show.</summary>
    public sealed record SearchSourceData(string? Name, IReadOnlyList<SearchEntry> Entries);

    public sealed record SearchHitDto(SearchSourceKind Kind, Guid? SourceId, string? SourceName, int Surah, int Verse, string Text);

    /// <summary>NextOffset is set when there are more results.</summary>
    public sealed record SearchResultDto(IReadOnlyList<SearchHitDto> Items, int? NextOffset);

    public sealed record SearchRebuildResultDto(int QuranVerses, int Translations, int Tafsirs);

    /// <summary>The search index (ADR-005). Writes save at once, apart from the unit of work of the use case.</summary>
    public interface ISearchIndex
    {
        /// <summary>Replaces every document of one source with these entries (sourceId is Guid.Empty for the Quran).</summary>
        Task ReplaceSourceAsync(SearchSourceKind kind, Guid sourceId, SearchSourceData data, CancellationToken cancellationToken);

        /// <summary>Changes the text of verses that are already indexed (UC-52 revisions).</summary>
        Task UpdateEntriesAsync(SearchSourceKind kind, Guid sourceId, IReadOnlyList<SearchEntry> entries, CancellationToken cancellationToken);

        Task<SearchResultDto> SearchAsync(
            IReadOnlyList<string> words, SearchSourceKind? kind, Guid? sourceId, int offset, int limit, CancellationToken cancellationToken);
    }

    /// <summary>Reads the approved content that is turned into search documents.</summary>
    public interface ISearchSources
    {
        Task<SearchSourceData> GetQuranAsync(CancellationToken cancellationToken);

        /// <summary>Null when the translation does not exist or is not published.</summary>
        Task<SearchSourceData?> GetPublishedTranslationAsync(Guid id, CancellationToken cancellationToken);

        Task<SearchSourceData?> GetPublishedTafsirAsync(Guid id, CancellationToken cancellationToken);

        Task<IReadOnlyList<Guid>> ListPublishedTranslationIdsAsync(CancellationToken cancellationToken);

        Task<IReadOnlyList<Guid>> ListPublishedTafsirIdsAsync(CancellationToken cancellationToken);
    }
}
