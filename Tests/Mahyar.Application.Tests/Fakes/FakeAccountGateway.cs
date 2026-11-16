using Mahyar.Application.Identity;
using Mahyar.Domain.SharedKernel;

namespace Mahyar.Application.Tests.Fakes
{
    /// <summary>
    /// In-memory IAccountGateway. The result of CreateDisabledAccountAsync is configurable; EnableAccountAsync
    /// and DeleteAccountAsync fail with their exception when their switch is on. Calls go to a shared log.
    /// </summary>
    public sealed class FakeAccountGateway : IAccountGateway
    {
        private readonly List<string> _calls;

        public FakeAccountGateway(List<string> calls)
        {
            _calls = calls;
        }

        /// <summary>Result returned by CreateDisabledAccountAsync. Defaults to success.</summary>
        public AccountCreationResult CreationResult { get; set; } = AccountCreationResult.Success();

        public bool ThrowOnEnable { get; set; }

        public bool ThrowOnDelete { get; set; }

        /// <summary>The exception returned as a faulted task when ThrowOnEnable is on.</summary>
        public Exception EnableException { get; } = new InvalidOperationException("The account could not be enabled.");

        /// <summary>The exception returned as a faulted task when ThrowOnDelete is on.</summary>
        public Exception DeleteException { get; } = new InvalidOperationException("The account could not be deleted.");

        /// <summary>Ids returned by ListAbandonedRegistrationsAsync, in order. At most maxCount are returned.</summary>
        public List<UserId> AbandonedIds { get; } = new List<UserId>();

        /// <summary>The createdBeforeUtc argument of the last ListAbandonedRegistrationsAsync call.</summary>
        public DateTime? LastAbandonedCutoff { get; private set; }

        /// <summary>The maxCount argument of the last ListAbandonedRegistrationsAsync call.</summary>
        public int? LastAbandonedMaxCount { get; private set; }

        /// <summary>Ids of accounts whose DeleteAccountAsync call did not throw, in call order.</summary>
        public List<UserId> DeletedUserIds { get; } = new List<UserId>();

        /// <summary>Ids whose DeleteAccountAsync call throws DeleteException.</summary>
        public HashSet<UserId> ThrowOnDeleteFor { get; } = new HashSet<UserId>();

        public UserId? CreatedUserId { get; private set; }

        public Email? CreatedEmail { get; private set; }

        public string? CreatedPassword { get; private set; }

        /// <summary>The cancellation token the last DeleteAccountAsync call received.</summary>
        public CancellationToken DeleteCancellationToken { get; private set; }

        public Task<AccountCreationResult> CreateDisabledAccountAsync(
            UserId userId,
            Email email,
            string password,
            CancellationToken cancellationToken)
        {
            _calls.Add("CreateDisabledAccount");
            CreatedUserId = userId;
            CreatedEmail = email;
            CreatedPassword = password;
            return Task.FromResult(CreationResult);
        }

        public Task EnableAccountAsync(UserId userId, CancellationToken cancellationToken)
        {
            _calls.Add("EnableAccount");
            return ThrowOnEnable ? Task.FromException(EnableException) : Task.CompletedTask;
        }

        public Task<IReadOnlyList<UserId>> ListAbandonedRegistrationsAsync(DateTime createdBeforeUtc, int maxCount, CancellationToken cancellationToken)
        {
            _calls.Add("ListAbandoned");
            LastAbandonedCutoff = createdBeforeUtc;
            LastAbandonedMaxCount = maxCount;
            IReadOnlyList<UserId> ids = AbandonedIds.Take(maxCount).ToList();
            return Task.FromResult(ids);
        }

        public Task DeleteAccountAsync(UserId userId, CancellationToken cancellationToken)
        {
            _calls.Add("DeleteAccount");
            DeleteCancellationToken = cancellationToken;
            if (ThrowOnDelete || ThrowOnDeleteFor.Contains(userId))
            {
                return Task.FromException(DeleteException);
            }

            DeletedUserIds.Add(userId);
            return Task.CompletedTask;
        }
    }
}
