using System.Threading;
using System.Threading.Tasks;
using Mahyar.Application.Common;
using Mahyar.Domain.SharedKernel;

namespace Mahyar.Application.QuranContent.Uc06OpenSurah
{
    /// <summary>UC-06 Open Surah. Orchestration only; reads through IQuranReadQueries.</summary>
    public sealed class Uc06OpenSurahHandler : IQueryHandler<Uc06OpenSurahQuery, SurahDetailDto>
    {
        private readonly IQuranReadQueries _queries;

        public Uc06OpenSurahHandler(IQuranReadQueries queries)
        {
            _queries = queries;
        }

        public async Task<SurahDetailDto> HandleAsync(Uc06OpenSurahQuery query, CancellationToken cancellationToken)
        {
            // An invalid number throws ArgumentException from the Domain before any port is called.
            var number = SurahNumber.Create(query.SurahNumber);

            var detail = await _queries.GetSurahAsync(number, cancellationToken);
            if (detail is null)
                throw new NotFoundException("quran.surah_not_found", "The surah was not found.");

            return detail;
        }
    }
}
