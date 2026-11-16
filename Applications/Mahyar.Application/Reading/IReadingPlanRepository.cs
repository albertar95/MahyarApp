using System.Threading;
using System.Threading.Tasks;
using Mahyar.Domain.Reading;
using Mahyar.Domain.SharedKernel;

namespace Mahyar.Application.Reading
{
    /// <summary>Repository for the ReadingPlan aggregate. Implemented in Mahyar.Persistence (ADR-001).</summary>
    public interface IReadingPlanRepository
    {
        Task<ReadingPlan?> GetByIdAsync(ReadingPlanId id, CancellationToken cancellationToken);

        void Add(ReadingPlan plan);
    }
}
