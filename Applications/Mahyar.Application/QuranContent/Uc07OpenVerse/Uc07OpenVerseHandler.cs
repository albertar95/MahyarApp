using System.Threading;
using System.Threading.Tasks;
using Mahyar.Application.Common;
using Mahyar.Domain.SharedKernel;

namespace Mahyar.Application.QuranContent.Uc07OpenVerse
{
    /// <summary>UC-07 Open Verse. Orchestration only; reads through IQuranReadQueries.</summary>
    public sealed class Uc07OpenVerseHandler : IQueryHandler<Uc07OpenVerseQuery, VerseDetailDto>
    {
        private readonly IQuranReadQueries _queries;

        public Uc07OpenVerseHandler(IQuranReadQueries queries)
        {
            _queries = queries;
        }

        public async Task<VerseDetailDto> HandleAsync(Uc07OpenVerseQuery query, CancellationToken cancellationToken)
        {
            // Invalid numbers throw ArgumentException from the Domain before any port is called.
            var reference = VerseReference.Create(query.SurahNumber, query.VerseNumber);

            var detail = await _queries.GetVerseAsync(reference, cancellationToken);
            if (detail is null)
                throw new NotFoundException("quran.verse_not_found", "The verse was not found.");

            return detail;
        }
    }
}
