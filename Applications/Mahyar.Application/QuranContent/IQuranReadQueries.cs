using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Mahyar.Domain.SharedKernel;

namespace Mahyar.Application.QuranContent
{
    /// <summary>
    /// Read-side query port for Quran content (ADR-004 point 4). Implemented in Mahyar.Persistence.
    /// Handlers use it instead of touching aggregates.
    /// </summary>
    public interface IQuranReadQueries
    {
        Task<IReadOnlyList<SurahSummaryDto>> ListSurahsAsync(CancellationToken cancellationToken);

        Task<SurahDetailDto?> GetSurahAsync(SurahNumber number, CancellationToken cancellationToken);

        Task<VerseDetailDto?> GetVerseAsync(VerseReference reference, CancellationToken cancellationToken);
    }
}
