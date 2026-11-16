using System.Threading;
using System.Threading.Tasks;
using Mahyar.Domain.Reading;
using Mahyar.Domain.SharedKernel;

namespace Mahyar.Application.Reading
{
    /// <summary>Repository for the ReadingSession aggregate. Implemented in Mahyar.Persistence (ADR-001).</summary>
    public interface IReadingSessionRepository
    {
        Task<ReadingSession?> GetByIdAsync(ReadingSessionId id, CancellationToken cancellationToken);

        void Add(ReadingSession session);
    }
}
