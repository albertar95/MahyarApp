using Mahyar.Application.Reading;
using Mahyar.Domain.Reading;
using Mahyar.Domain.SharedKernel;
using Microsoft.EntityFrameworkCore;

namespace Mahyar.Persistence.Reading
{
    /// <summary>
    /// EF Core implementation of IReadingPlanRepository (UC-21, UC-22, UC-23, UC-24). Loads and adds only;
    /// the handlers check ownership and the unit of work saves.
    /// </summary>
    public sealed class ReadingPlanRepository : IReadingPlanRepository
    {
        private readonly MahyarDbContext _context;

        public ReadingPlanRepository(MahyarDbContext context)
        {
            _context = context;
        }

        public Task<ReadingPlan?> GetByIdAsync(ReadingPlanId id, CancellationToken cancellationToken)
        {
            // Owned values (goal, range, progress, positions) are loaded with the plan; the load is tracked.
            return _context.Set<ReadingPlan>()
                .FirstOrDefaultAsync(plan => plan.Id == id, cancellationToken);
        }

        public void Add(ReadingPlan plan)
        {
            _context.Set<ReadingPlan>().Add(plan);
        }
    }
}
