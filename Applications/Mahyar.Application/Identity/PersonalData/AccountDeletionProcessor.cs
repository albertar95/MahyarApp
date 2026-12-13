using Mahyar.Application.Common;
using Mahyar.Domain.SharedKernel;

namespace Mahyar.Application.Identity.PersonalData
{
    /// <summary>
    /// UC-56 background work: deletes a user whose grace period has ended. Order: the data of each context and the
    /// export packages, then the identity account, then the User. Every step can be repeated, so a failure is retried
    /// by the next run, and UserDeleted is published only after everything else succeeded.
    /// </summary>
    public sealed class AccountDeletionProcessor
    {
        private readonly IAccountStatusQueries _statuses;
        private readonly IUserRepository _users;
        private readonly IEnumerable<IPersonalDataSection> _sections;
        private readonly IDataExportStore _exports;
        private readonly IAccountGateway _accounts;
        private readonly IUnitOfWork _unitOfWork;
        private readonly TimeProvider _timeProvider;
        private readonly PersonalDataOptions _options;

        public AccountDeletionProcessor(
            IAccountStatusQueries statuses,
            IUserRepository users,
            IEnumerable<IPersonalDataSection> sections,
            IDataExportStore exports,
            IAccountGateway accounts,
            IUnitOfWork unitOfWork,
            TimeProvider timeProvider,
            PersonalDataOptions options)
        {
            _statuses = statuses;
            _users = users;
            _sections = sections;
            _exports = exports;
            _accounts = accounts;
            _unitOfWork = unitOfWork;
            _timeProvider = timeProvider;
            _options = options;
        }

        public Task<IReadOnlyList<UserId>> ListDueAsync(CancellationToken cancellationToken) =>
            _statuses.ListDueForDeletionAsync(
                _timeProvider.GetUtcNow().UtcDateTime - _options.DeletionSafetyDelay, _options.BatchSize, cancellationToken);

        /// <summary>Returns true when the user was deleted, false when there is nothing to do.</summary>
        public async Task<bool> DeleteAsync(UserId userId, CancellationToken cancellationToken)
        {
            var now = _timeProvider.GetUtcNow().UtcDateTime;
            var user = await _users.GetByIdAsync(userId, cancellationToken);
            if (user is null || !user.IsDueForDeletion(now - _options.DeletionSafetyDelay))
            {
                return false;
            }

            foreach (var section in _sections)
            {
                await section.DeleteAsync(userId, cancellationToken);
            }

            await _exports.DeleteAllForUserAsync(userId, cancellationToken);
            await _accounts.DeleteAccountAsync(userId, cancellationToken);

            user.MarkDeleted(now);
            _users.Remove(user);
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            return true;
        }
    }
}
