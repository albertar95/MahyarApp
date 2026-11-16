using Mahyar.Application.Common;

namespace Mahyar.Application.Identity.Cleanup
{
    /// <summary>
    /// Removes abandoned registrations: identity accounts never enabled and older than the minimum age,
    /// plus their Domain User if one exists (ADR-002 point 3, finding S3). The User is removed and saved
    /// before the account is deleted. The first failure stops the batch without throwing; cancellation propagates.
    /// </summary>
    public sealed class OrphanAccountCleanup
    {
        private readonly IAccountGateway _accounts;
        private readonly IUserRepository _users;
        private readonly IUnitOfWork _unitOfWork;
        private readonly TimeProvider _timeProvider;
        private readonly OrphanAccountCleanupOptions _options;

        public OrphanAccountCleanup(
            IAccountGateway accounts,
            IUserRepository users,
            IUnitOfWork unitOfWork,
            TimeProvider timeProvider,
            OrphanAccountCleanupOptions options)
        {
            _accounts = accounts;
            _users = users;
            _unitOfWork = unitOfWork;
            _timeProvider = timeProvider;
            _options = options;
        }

        public async Task<OrphanAccountCleanupResult> RunOnceAsync(CancellationToken cancellationToken)
        {
            var cutoff = _timeProvider.GetUtcNow().UtcDateTime - _options.MinimumAge;
            var ids = await _accounts.ListAbandonedRegistrationsAsync(cutoff, _options.BatchSize, cancellationToken);

            var accountsRemoved = 0;
            var usersRemoved = 0;
            var stopped = false;

            foreach (var id in ids)
            {
                try
                {
                    var user = await _users.GetByIdAsync(id, cancellationToken);
                    if (user is not null)
                    {
                        _users.Remove(user);
                        await _unitOfWork.SaveChangesAsync(cancellationToken);
                        usersRemoved++;
                    }

                    await _accounts.DeleteAccountAsync(id, cancellationToken);
                    accountsRemoved++;
                }
                catch (OperationCanceledException)
                {
                    throw;
                }
                catch (Exception)
                {
                    stopped = true;
                    break;
                }
            }

            return new OrphanAccountCleanupResult(ids.Count, accountsRemoved, usersRemoved, stopped);
        }
    }
}
