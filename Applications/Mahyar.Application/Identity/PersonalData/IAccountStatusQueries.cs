using Mahyar.Domain.SharedKernel;

namespace Mahyar.Application.Identity.PersonalData
{
    public enum AccountStatus
    {
        Missing = 0,
        Active = 1,
        PendingDeletion = 2
    }

    /// <summary>Read-only checks of the deletion state of users (UC-56). Implemented in Mahyar.Persistence.</summary>
    public interface IAccountStatusQueries
    {
        Task<AccountStatus> GetStatusAsync(UserId userId, CancellationToken cancellationToken);

        /// <summary>Users whose grace period ended at or before <paramref name="nowUtc"/>, oldest first.</summary>
        Task<IReadOnlyList<UserId>> ListDueForDeletionAsync(DateTime nowUtc, int maxCount, CancellationToken cancellationToken);
    }
}
