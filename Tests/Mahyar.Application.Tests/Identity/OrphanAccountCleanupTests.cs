using Mahyar.Application.Identity;
using Mahyar.Application.Identity.Cleanup;
using Mahyar.Application.Tests.Fakes;
using Mahyar.Domain.Identity;
using Mahyar.Domain.SharedKernel;

namespace Mahyar.Application.Tests.Identity
{
    public class OrphanAccountCleanupTests
    {
        private static readonly DateTimeOffset Now = new(2026, 11, 16, 12, 0, 0, TimeSpan.Zero);

        private readonly List<string> _calls = new List<string>();
        private readonly FakeAccountGateway _accounts;
        private readonly FakeUserRepository _users;
        private readonly FakeUnitOfWork _unitOfWork;
        private readonly FixedClock _clock = new FixedClock(Now);

        public OrphanAccountCleanupTests()
        {
            _accounts = new FakeAccountGateway(_calls);
            _users = new FakeUserRepository(_calls);
            _unitOfWork = new FakeUnitOfWork(_calls);
        }

        private OrphanAccountCleanup CreateCleanup(int batchSize = 100) =>
            new OrphanAccountCleanup(_accounts, _users, _unitOfWork, _clock, CreateOptions(batchSize));

        private static OrphanAccountCleanupOptions CreateOptions(int batchSize = 100) =>
            new OrphanAccountCleanupOptions { MinimumAge = TimeSpan.FromHours(24), BatchSize = batchSize };

        private static User NewUser(UserId id) =>
            User.Register(
                id,
                Email.Create("stale@example.com"),
                DisplayName.Create("Stale"),
                Language.Create("fa"),
                TimeZoneId.Create("UTC"));

        [Fact]
        public async Task RunOnceAsync_Always_PassesCutoffOneMinimumAgeBeforeNowAndTheBatchSize()
        {
            await CreateCleanup(batchSize: 7).RunOnceAsync(CancellationToken.None);

            Assert.Equal(Now.AddHours(-24).UtcDateTime, _accounts.LastAbandonedCutoff);
            Assert.Equal(7, _accounts.LastAbandonedMaxCount);
        }

        [Fact]
        public async Task RunOnceAsync_NoAbandonedIds_ReturnsZeroResultAndDeletesNothing()
        {
            var result = await CreateCleanup().RunOnceAsync(CancellationToken.None);

            Assert.Equal(new OrphanAccountCleanupResult(0, 0, 0, false), result);
            Assert.DoesNotContain("DeleteAccount", _calls);
        }

        [Fact]
        public async Task RunOnceAsync_IdWithStoredUser_RemovesTheUserThenDeletesTheAccount()
        {
            var id = UserId.New();
            _accounts.AbandonedIds.Add(id);
            _users.Stored[id] = NewUser(id);

            var result = await CreateCleanup().RunOnceAsync(CancellationToken.None);

            Assert.Equal(new[] { "ListAbandoned", "GetById", "Remove", "SaveChanges", "DeleteAccount" }, _calls);
            Assert.Equal(new OrphanAccountCleanupResult(1, 1, 1, false), result);
        }

        [Fact]
        public async Task RunOnceAsync_IdWithoutStoredUser_DeletesOnlyTheAccount()
        {
            _accounts.AbandonedIds.Add(UserId.New());

            var result = await CreateCleanup().RunOnceAsync(CancellationToken.None);

            Assert.Equal(new[] { "ListAbandoned", "GetById", "DeleteAccount" }, _calls);
            Assert.Equal(new OrphanAccountCleanupResult(1, 1, 0, false), result);
        }

        [Fact]
        public async Task RunOnceAsync_DeleteFails_StopsBatchWithoutThrowing()
        {
            var first = UserId.New();
            var second = UserId.New();
            _accounts.AbandonedIds.Add(first);
            _accounts.AbandonedIds.Add(second);
            _accounts.ThrowOnDeleteFor.Add(first);
            _users.Stored[first] = NewUser(first);

            var result = await CreateCleanup().RunOnceAsync(CancellationToken.None);

            // The second id is never read or deleted.
            Assert.Equal(new[] { "ListAbandoned", "GetById", "Remove", "SaveChanges", "DeleteAccount" }, _calls);
            Assert.Equal(new OrphanAccountCleanupResult(2, 0, 1, true), result);
        }

        [Fact]
        public async Task RunOnceAsync_OperationCanceled_Propagates()
        {
            var cleanup = new OrphanAccountCleanup(
                new CancelledAccountGateway(), _users, _unitOfWork, _clock, CreateOptions());

            await Assert.ThrowsAsync<OperationCanceledException>(() => cleanup.RunOnceAsync(CancellationToken.None));
        }

        private sealed class FixedClock : TimeProvider
        {
            private readonly DateTimeOffset _now;

            public FixedClock(DateTimeOffset now)
            {
                _now = now;
            }

            public override DateTimeOffset GetUtcNow() => _now;
        }

        /// <summary>An account gateway whose clean-up query reports cancellation.</summary>
        private sealed class CancelledAccountGateway : IAccountGateway
        {
            public Task<AccountCreationResult> CreateDisabledAccountAsync(
                UserId userId,
                Email email,
                string password,
                CancellationToken cancellationToken) =>
                throw new NotSupportedException("The clean-up tests do not create accounts.");

            public Task EnableAccountAsync(UserId userId, CancellationToken cancellationToken) =>
                throw new NotSupportedException("The clean-up tests do not enable accounts.");

            public Task DeleteAccountAsync(UserId userId, CancellationToken cancellationToken) =>
                throw new NotSupportedException("The clean-up tests do not delete accounts here.");

            public Task<IReadOnlyList<UserId>> ListAbandonedRegistrationsAsync(
                DateTime createdBeforeUtc,
                int maxCount,
                CancellationToken cancellationToken) =>
                Task.FromException<IReadOnlyList<UserId>>(new OperationCanceledException());
        }
    }
}
