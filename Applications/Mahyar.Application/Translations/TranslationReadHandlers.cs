using Mahyar.Application.Common;
using Mahyar.Domain.QuranContent;
using Mahyar.Domain.SharedKernel;

namespace Mahyar.Application.Translations
{
    public sealed record ListPublishedTranslationsQuery;

    public sealed record ListAllTranslationsQuery;

    /// <summary>UC-36 for one verse; this is also what UC-08 (selecting a translation) reads.</summary>
    public sealed record ViewTranslationVerseQuery(Guid TranslationId, int Surah, int Verse);

    /// <summary>UC-36 for a whole surah, so that a reader can switch the translation of a page (UC-08).</summary>
    public sealed record ViewTranslationSurahQuery(Guid TranslationId, int Surah);

    public sealed class TranslationReadHandlers :
        IQueryHandler<ListPublishedTranslationsQuery, TranslationList<TranslationInfoDto>>,
        IQueryHandler<ListAllTranslationsQuery, TranslationList<TranslationAdminDto>>,
        IQueryHandler<ViewTranslationVerseQuery, TranslationVerseResult>,
        IQueryHandler<ViewTranslationSurahQuery, TranslationSurahResult>
    {
        private readonly ITranslationQueries _queries;

        public TranslationReadHandlers(ITranslationQueries queries)
        {
            _queries = queries;
        }

        public async Task<TranslationList<TranslationInfoDto>> HandleAsync(
            ListPublishedTranslationsQuery query, CancellationToken cancellationToken) =>
            new(await _queries.ListPublishedAsync(cancellationToken));

        public async Task<TranslationList<TranslationAdminDto>> HandleAsync(
            ListAllTranslationsQuery query, CancellationToken cancellationToken) =>
            new(await _queries.ListAllAsync(cancellationToken));

        public async Task<TranslationVerseResult> HandleAsync(ViewTranslationVerseQuery query, CancellationToken cancellationToken)
        {
            var reference = VerseReference.Create(query.Surah, query.Verse);
            var id = TranslationId.From(query.TranslationId);
            var info = await RequirePublishedAsync(id, cancellationToken);

            var text = await _queries.GetVerseTextAsync(id, reference, cancellationToken)
                ?? throw new NotFoundException("quran.verse_not_found", "The verse was not found.");

            return new TranslationVerseResult(info, text);
        }

        public async Task<TranslationSurahResult> HandleAsync(ViewTranslationSurahQuery query, CancellationToken cancellationToken)
        {
            var surah = SurahNumber.Create(query.Surah);
            var id = TranslationId.From(query.TranslationId);
            var info = await RequirePublishedAsync(id, cancellationToken);

            return new TranslationSurahResult(info, query.Surah, await _queries.GetSurahTextsAsync(id, surah, cancellationToken));
        }

        // an unpublished translation answers like a missing one
        private async Task<TranslationInfoDto> RequirePublishedAsync(TranslationId id, CancellationToken cancellationToken) =>
            await _queries.GetPublishedAsync(id, cancellationToken)
                ?? throw new NotFoundException("translation.not_found", "The translation was not found.");
    }
}
