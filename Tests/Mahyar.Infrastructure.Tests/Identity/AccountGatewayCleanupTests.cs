using Mahyar.Domain.SharedKernel;
using Mahyar.Infrastructure.Identity;
using Mahyar.Infrastructure.Tests.RefreshTokens;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Mahyar.Infrastructure.Tests.Identity
{
    /// <summary>Clean-up rules of <see cref="AccountGateway"/> (enabled timestamp, abandoned-registration query) on EF InMemory.</summary>
    public sealed class AccountGatewayCleanupTests : IDisposable
    {
        private const string Password = "Correct-Horse-Battery-77";
        private static readonly DateTimeOffset Start = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

        private readonly ServiceProvider _provider;
        private readonly IServiceScope _scope;
        private readonly MahyarIdentityDbContext _db;
        private readonly FakeTimeProvider _clock = new FakeTimeProvider(Start);
        private readonly AccountGateway _gateway;

        public AccountGatewayCleanupTests()
        {
            var databaseName = Guid.NewGuid().ToString();
            var services = new ServiceCollection();
            services.AddLogging();
            services.AddDbContext<MahyarIdentityDbContext>(options =>
                options.UseInMemoryDatabase(databaseName));
            services.AddIdentityCore<MahyarAccount>(options =>
                {
                    options.User.RequireUniqueEmail = true;
                })
                .AddEntityFrameworkStores<MahyarIdentityDbContext>();

            _provider = services.BuildServiceProvider();
            _scope = _provider.CreateScope();
            _db = _scope.ServiceProvider.GetRequiredService<MahyarIdentityDbContext>();
            var users = _scope.ServiceProvider.GetRequiredService<UserManager<MahyarAccount>>();
            _gateway = new AccountGateway(users, _clock);
        }

        public void Dispose()
        {
            _scope.Dispose();
            _provider.Dispose();
        }

        private async Task<UserId> CreateAsync(string email)
        {
            var id = UserId.New();
            await _gateway.CreateDisabledAccountAsync(id, Email.Create(email), Password, CancellationToken.None);
            return id;
        }

        private Task<MahyarAccount> FindAsync(UserId id) =>
            _db.Users.SingleAsync(u => u.DomainUserId == id.Value);

        private Task<IReadOnlyList<UserId>> ListAbandonedAsync(DateTime cutoffUtc, int maxCount) =>
            _gateway.ListAbandonedRegistrationsAsync(cutoffUtc, maxCount, CancellationToken.None);

        [Fact]
        public async Task CreateDisabledAccountAsync_Always_SetsCreatedAtUtcFromTheClock()
        {
            var id = await CreateAsync("created@example.com");

            var account = await FindAsync(id);

            Assert.Equal(Start.UtcDateTime, account.CreatedAtUtc);
        }

        [Fact]
        public async Task EnableAccountAsync_Always_SetsEnabledAtUtcFromTheClock()
        {
            var id = await CreateAsync("enabled@example.com");
            _clock.Advance(TimeSpan.FromHours(2));

            await _gateway.EnableAccountAsync(id, CancellationToken.None);

            var account = await FindAsync(id);
            Assert.Equal(Start.AddHours(2).UtcDateTime, account.EnabledAtUtc);
        }

        [Fact]
        public async Task ListAbandonedRegistrationsAsync_NewerThanCutoff_IsNotReturned()
        {
            var old = await CreateAsync("old@example.com");
            _clock.Advance(TimeSpan.FromHours(2));
            await CreateAsync("new@example.com");

            var ids = await ListAbandonedAsync(Start.AddHours(1).UtcDateTime, 10);

            Assert.Equal(new[] { old }, ids);
        }

        [Fact]
        public async Task ListAbandonedRegistrationsAsync_EnabledAccount_IsNotReturned()
        {
            var enabled = await CreateAsync("enabled-first@example.com");
            await _gateway.EnableAccountAsync(enabled, CancellationToken.None);
            var pending = await CreateAsync("pending@example.com");

            var ids = await ListAbandonedAsync(Start.AddHours(1).UtcDateTime, 10);

            Assert.Equal(new[] { pending }, ids);
        }

        [Fact]
        public async Task ListAbandonedRegistrationsAsync_AccountDisabledAgainAfterEnabling_IsNotReturned()
        {
            var id = await CreateAsync("again@example.com");
            await _gateway.EnableAccountAsync(id, CancellationToken.None);
            var account = await FindAsync(id);
            account.IsEnabled = false;
            await _db.SaveChangesAsync();

            var ids = await ListAbandonedAsync(Start.AddHours(1).UtcDateTime, 10);

            Assert.Empty(ids);
        }

        [Fact]
        public async Task ListAbandonedRegistrationsAsync_Always_ReturnsOldestFirst()
        {
            var first = await CreateAsync("first@example.com");
            _clock.Advance(TimeSpan.FromMinutes(20));
            var second = await CreateAsync("second@example.com");
            // Swap the timestamps so the oldest account was inserted second.
            var firstAccount = await FindAsync(first);
            firstAccount.CreatedAtUtc = Start.AddMinutes(40).UtcDateTime;
            await _db.SaveChangesAsync();

            var ids = await ListAbandonedAsync(Start.AddHours(1).UtcDateTime, 10);

            Assert.Equal(new[] { second, first }, ids);
        }

        [Fact]
        public async Task ListAbandonedRegistrationsAsync_MoreCandidatesThanMaxCount_ReturnsMaxCount()
        {
            await CreateAsync("one@example.com");
            await CreateAsync("two@example.com");
            await CreateAsync("three@example.com");

            var ids = await ListAbandonedAsync(Start.AddHours(1).UtcDateTime, 2);

            Assert.Equal(2, ids.Count);
        }
    }
}
