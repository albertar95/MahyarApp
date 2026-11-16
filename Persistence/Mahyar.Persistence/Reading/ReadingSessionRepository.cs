using Mahyar.Application.Reading;
using Mahyar.Domain.Reading;
using Mahyar.Domain.SharedKernel;
using Microsoft.EntityFrameworkCore;

namespace Mahyar.Persistence.Reading
{
    /// <summary>
    /// EF Core implementation of IReadingSessionRepository (UC-23, UC-24). Loads and adds only;
    /// the handlers check ownership and the unit of work saves.
    /// </summary>
    public sealed class ReadingSessionRepository : IReadingSessionRepository
    {
        private readonly MahyarDbContext _context;

        public ReadingSessionRepository(MahyarDbContext context)
        {
            _context = context;
        }

        public Task<ReadingSession?> GetByIdAsync(ReadingSessionId id, CancellationToken cancellationToken)
        {
            // The owned LastPosition is loaded with the session; the load is tracked.
            return _context.Set<ReadingSession>()
                .FirstOrDefaultAsync(session => session.Id == id, cancellationToken);
        }

        public void Add(ReadingSession session)
        {
            _context.Set<ReadingSession>().Add(session);
        }
    }
}
