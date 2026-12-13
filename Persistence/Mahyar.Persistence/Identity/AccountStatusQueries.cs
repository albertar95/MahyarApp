using Mahyar.Application.Identity.PersonalData;
using Mahyar.Domain.SharedKernel;
using Microsoft.EntityFrameworkCore;

namespace Mahyar.Persistence.Identity
{
    /// <summary>EF Core implementation of IAccountStatusQueries (UC-56).</summary>
    public sealed class AccountStatusQueries : IAccountStatusQueries
    {
        private readonly MahyarDbContext _context;

        public AccountStatusQueries(MahyarDbContext context)
        {
            _context = context;
        }

        public async Task<AccountStatus> GetStatusAsync(UserId userId, CancellationToken cancellationToken)
        {
            var found = await _context.Users
                .AsNoTracking()
                .Where(user => user.Id == userId)
                .Select(user => new { user.ScheduledDeletionAtUtc })
                .FirstOrDefaultAsync(cancellationToken);

            if (found is null)
            {
                return AccountStatus.Missing;
            }

            return found.ScheduledDeletionAtUtc is null ? AccountStatus.Active : AccountStatus.PendingDeletion;
        }

        public async Task<IReadOnlyList<UserId>> ListDueForDeletionAsync(DateTime nowUtc, int maxCount, CancellationToken cancellationToken) =>
            await _context.Users
                .AsNoTracking()
                .Where(user => user.ScheduledDeletionAtUtc != null && user.ScheduledDeletionAtUtc <= nowUtc)
                .OrderBy(user => user.ScheduledDeletionAtUtc)
                .Select(user => user.Id)
                .Take(maxCount)
                .ToListAsync(cancellationToken);
    }
}
