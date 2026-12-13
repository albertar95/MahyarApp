using Mahyar.Domain.SharedKernel;

namespace Mahyar.Application.Identity.PersonalData
{
    /// <summary>Storage of export requests and packages (UC-55). Implemented in Mahyar.Persistence.</summary>
    public interface IDataExportStore
    {
        /// <summary>Adds a new request; the unit of work saves. A user can have only one pending export.</summary>
        void Add(DataExport export);

        /// <summary>The user's exports, newest first, without packages.</summary>
        Task<IReadOnlyList<DataExportSummary>> ListAsync(UserId userId, CancellationToken cancellationToken);

        /// <summary>The export with this id if it belongs to the user, with its package; not tracked for changes.</summary>
        Task<DataExport?> FindOwnedAsync(UserId userId, Guid id, CancellationToken cancellationToken);

        /// <summary>The export with this id, tracked, so that the unit of work saves its changes.</summary>
        Task<DataExport?> FindAsync(Guid id, CancellationToken cancellationToken);

        Task<IReadOnlyList<Guid>> ListPendingIdsAsync(int maxCount, CancellationToken cancellationToken);

        /// <summary>Removes and saves every export whose expiry is at or before <paramref name="nowUtc"/>.</summary>
        Task<int> DeleteExpiredAsync(DateTime nowUtc, CancellationToken cancellationToken);

        /// <summary>Removes and saves every export of the user (UC-56).</summary>
        Task DeleteAllForUserAsync(UserId userId, CancellationToken cancellationToken);
    }
}
