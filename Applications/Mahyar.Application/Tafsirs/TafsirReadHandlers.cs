using Mahyar.Application.Common;
using Mahyar.Domain.QuranContent;
using Mahyar.Domain.SharedKernel;

namespace Mahyar.Application.Tafsirs
{
    public sealed record ListPublishedTafsirsQuery;

    public sealed record ListAllTafsirsQuery;

    /// <summary>UC-36 for one verse; this is also what UC-08 (selecting a tafsir) reads.</summary>
    public sealed record ViewTafsirVerseQuery(Guid TafsirId, int Surah, int Verse);

    /// <summary>UC-36 for a whole surah, so that a reader can switch the tafsir of a page (UC-08).</summary>
    public sealed record ViewTafsirSurahQuery(Guid TafsirId, int Surah);

    public sealed class TafsirReadHandlers :
        IQueryHandler<ListPublishedTafsirsQuery, TafsirList<TafsirInfoDto>>,
        IQueryHandler<ListAllTafsirsQuery, TafsirList<TafsirAdminDto>>,
        IQueryHandler<ViewTafsirVerseQuery, TafsirVerseResult>,
        IQueryHandler<ViewTafsirSurahQuery, TafsirSurahResult>
    {
        private readonly ITafsirQueries _queries;

        public TafsirReadHandlers(ITafsirQueries queries)
        {
            _queries = queries;
        }

        public async Task<TafsirList<TafsirInfoDto>> HandleAsync(
            ListPublishedTafsirsQuery query, CancellationToken cancellationToken) =>
            new(await _queries.ListPublishedAsync(cancellationToken));

        public async Task<TafsirList<TafsirAdminDto>> HandleAsync(
            ListAllTafsirsQuery query, CancellationToken cancellationToken) =>
            new(await _queries.ListAllAsync(cancellationToken));

        public async Task<TafsirVerseResult> HandleAsync(ViewTafsirVerseQuery query, CancellationToken cancellationToken)
        {
            var reference = VerseReference.Create(query.Surah, query.Verse);
            var id = TafsirId.From(query.TafsirId);
            var info = await RequirePublishedAsync(id, cancellationToken);

            var text = await _queries.GetVerseTextAsync(id, reference, cancellationToken)
                ?? throw new NotFoundException("quran.verse_not_found", "The verse was not found.");

            return new TafsirVerseResult(info, text);
        }

        public async Task<TafsirSurahResult> HandleAsync(ViewTafsirSurahQuery query, CancellationToken cancellationToken)
        {
            var surah = SurahNumber.Create(query.Surah);
            var id = TafsirId.From(query.TafsirId);
            var info = await RequirePublishedAsync(id, cancellationToken);

            return new TafsirSurahResult(info, query.Surah, await _queries.GetSurahTextsAsync(id, surah, cancellationToken));
        }

        // an unpublished tafsir answers like a missing one
        private async Task<TafsirInfoDto> RequirePublishedAsync(TafsirId id, CancellationToken cancellationToken) =>
            await _queries.GetPublishedAsync(id, cancellationToken)
                ?? throw new NotFoundException("tafsir.not_found", "The tafsir was not found.");
    }
}
