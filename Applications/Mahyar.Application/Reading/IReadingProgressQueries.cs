using System.Threading;
using System.Threading.Tasks;
using Mahyar.Domain.SharedKernel;

namespace Mahyar.Application.Reading
{
    /// <summary>
    /// Read-only port for UC-25 View Reading Progress. Implemented in Mahyar.Persistence.
    /// Returns null only when a plan id is given and no such plan belongs to the user.
    /// </summary>
    public interface IReadingProgressQueries
    {
        Task<ReadingProgressDto?> GetAsync(UserId userId, ReadingPlanId? planId, CancellationToken cancellationToken);
    }
}
