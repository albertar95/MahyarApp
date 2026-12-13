using Mahyar.Application.Identity.PersonalData;
using Mahyar.Domain.SharedKernel;
using Microsoft.EntityFrameworkCore;

namespace Mahyar.Persistence.Identity
{
    /// <summary>EF Core implementation of IDataExportStore (UC-55, UC-56).</summary>
    public sealed class DataExportStore : IDataExportStore
    {
        private readonly MahyarDbContext _context;

        public DataExportStore(MahyarDbContext context)
        {
            _context = context;
        }

        public void Add(DataExport export) => _context.DataExports.Add(export);

        public async Task<IReadOnlyList<DataExportSummary>> ListAsync(UserId userId, CancellationToken cancellationToken) =>
            await _context.DataExports
                .AsNoTracking()
                .Where(export => export.UserId == userId)
                .OrderByDescending(export => export.RequestedAtUtc)
                .Select(export => new DataExportSummary(
                    export.Id, export.Status, export.RequestedAtUtc, export.CompletedAtUtc, export.ExpiresAtUtc))
                .ToListAsync(cancellationToken);

        public Task<DataExport?> FindOwnedAsync(UserId userId, Guid id, CancellationToken cancellationToken) =>
            _context.DataExports
                .AsNoTracking()
                .FirstOrDefaultAsync(export => export.Id == id && export.UserId == userId, cancellationToken);

        public Task<DataExport?> FindAsync(Guid id, CancellationToken cancellationToken) =>
            _context.DataExports.FirstOrDefaultAsync(export => export.Id == id, cancellationToken);

        public async Task<IReadOnlyList<Guid>> ListPendingIdsAsync(int maxCount, CancellationToken cancellationToken) =>
            await _context.DataExports
                .AsNoTracking()
                .Where(export => export.Status == DataExportStatus.Pending)
                .OrderBy(export => export.RequestedAtUtc)
                .Select(export => export.Id)
                .Take(maxCount)
                .ToListAsync(cancellationToken);

        public async Task<int> DeleteExpiredAsync(DateTime nowUtc, CancellationToken cancellationToken)
        {
            var expired = await _context.DataExports
                .Where(export => export.ExpiresAtUtc != null && export.ExpiresAtUtc <= nowUtc)
                .ToListAsync(cancellationToken);
            _context.DataExports.RemoveRange(expired);
            await _context.SaveChangesAsync(cancellationToken);

            return expired.Count;
        }

        public async Task DeleteAllForUserAsync(UserId userId, CancellationToken cancellationToken)
        {
            var exports = await _context.DataExports
                .Where(export => export.UserId == userId)
                .ToListAsync(cancellationToken);
            _context.DataExports.RemoveRange(exports);
            await _context.SaveChangesAsync(cancellationToken);
        }
    }
}
