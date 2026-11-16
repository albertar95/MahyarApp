using System.Threading;
using System.Threading.Tasks;
using Mahyar.Application.Common;
using Mahyar.Domain.SharedKernel;

namespace Mahyar.Application.Reading.Uc25ViewReadingProgress
{
    /// <summary>UC-25 View Reading Progress. Query only; the read model is built by the IReadingProgressQueries port.</summary>
    public sealed class Uc25ViewReadingProgressHandler : IQueryHandler<Uc25ViewReadingProgressQuery, ReadingProgressDto>
    {
        private readonly IReadingProgressQueries _queries;

        public Uc25ViewReadingProgressHandler(IReadingProgressQueries queries)
        {
            _queries = queries;
        }

        public async Task<ReadingProgressDto> HandleAsync(Uc25ViewReadingProgressQuery query, CancellationToken cancellationToken)
        {
            var userId = UserId.From(query.UserId);
            ReadingPlanId? planId = query.PlanId is { } planGuid ? ReadingPlanId.From(planGuid) : null;

            // the port returns null only when a plan id was given and no such plan belongs to the user
            var progress = await _queries.GetAsync(userId, planId, cancellationToken);

            return progress ?? throw new NotFoundException("reading.plan_not_found", "The reading plan was not found.");
        }
    }
}
