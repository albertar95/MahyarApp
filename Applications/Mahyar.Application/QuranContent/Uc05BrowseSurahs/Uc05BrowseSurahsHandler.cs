using System.Threading;
using System.Threading.Tasks;
using Mahyar.Application.Common;

namespace Mahyar.Application.QuranContent.Uc05BrowseSurahs
{
    /// <summary>UC-05 Browse Surahs. Orchestration only; reads through IQuranReadQueries.</summary>
    public sealed class Uc05BrowseSurahsHandler : IQueryHandler<Uc05BrowseSurahsQuery, Uc05BrowseSurahsResult>
    {
        private readonly IQuranReadQueries _queries;

        public Uc05BrowseSurahsHandler(IQuranReadQueries queries)
        {
            _queries = queries;
        }

        public async Task<Uc05BrowseSurahsResult> HandleAsync(Uc05BrowseSurahsQuery query, CancellationToken cancellationToken)
        {
            var surahs = await _queries.ListSurahsAsync(cancellationToken);

            // F24: an empty list means the Quran content is not loaded.
            if (surahs.Count == 0)
                throw new NotFoundException("quran.content_unavailable", "Quran content is not available.");

            return new Uc05BrowseSurahsResult(surahs);
        }
    }
}
