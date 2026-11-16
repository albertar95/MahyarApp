using Mahyar.Application.Identity;
using Mahyar.Domain.SharedKernel;
using Mahyar.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Mahyar.Infrastructure.Tests.Identity
{
    /// <summary>Rules of <see cref="AuthenticationGateway"/> incl. S1 (lockout retry) and S2 (dummy hash) on EF InMemory.</summary>
    public sealed class AuthenticationGatewayTests : IDisposable
    {
        private const string Password = "Correct-Horse-9x";
        private const string WrongPassword = "Wrong-Horse-9x";

        private readonly ServiceProvider _provider;
        private readonly IServiceScope _scope;
        private readonly FlakyUserManager _users;
        private readonly CountingHasher _hasher = new();
        private readonly string _databaseName = Guid.NewGuid().ToString();
        private readonly MahyarIdentityDbContext _db;
        private readonly AuthenticationGateway _gateway;

        public AuthenticationGatewayTests()
        {
            var services = new ServiceCollection();
            services.AddLogging();
            services.AddDbContext<MahyarIdentityDbContext>(options =>
                options.UseInMemoryDatabase(_databaseName));
            services.AddIdentityCore<MahyarAccount>(options =>
                {
                    options.Lockout.MaxFailedAccessAttempts = 5;
                    options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
                    options.Lockout.AllowedForNewUsers = true;
                    options.User.RequireUniqueEmail = true;
                })
                .AddRoles<IdentityRole<Guid>>()
                .AddUserManager<FlakyUserManager>()
                .AddEntityFrameworkStores<MahyarIdentityDbContext>();

            _provider = services.BuildServiceProvider();
            _scope = _provider.CreateScope();
            _users = (FlakyUserManager)_scope.ServiceProvider.GetRequiredService<UserManager<MahyarAccount>>();
            _db = _scope.ServiceProvider.GetRequiredService<MahyarIdentityDbContext>();
            _gateway = new AuthenticationGateway(_users, _hasher, _db);
        }

        public void Dispose()
        {
            _scope.Dispose();
            _provider.Dispose();
        }

        private async Task<MahyarAccount> CreateAccountAsync(string email, bool enabled = true)
        {
            var account = new MahyarAccount
            {
                Id = Guid.NewGuid(),
                UserName = email,
                Email = email,
                DomainUserId = Guid.NewGuid(),
                IsEnabled = enabled
            };
            var result = await _users.CreateAsync(account, Password);
            Assert.True(result.Succeeded);
            return account;
        }

        [Fact]
        public async Task Right_password_succeeds_with_the_implicit_user_role()
        {
            var account = await CreateAccountAsync("a@example.com");

            var result = await _gateway.AuthenticateAsync(Email.Create("a@example.com"), Password, CancellationToken.None);

            Assert.True(result.Succeeded);
            Assert.Equal(UserId.From(account.DomainUserId), result.UserId);
            Assert.Contains("User", result.Roles);
        }

        [Fact]
        public async Task Wrong_password_five_times_locks_the_account_out()
        {
            await CreateAccountAsync("b@example.com");
            var email = Email.Create("b@example.com");

            for (var i = 0; i < 4; i++)
            {
                var attempt = await _gateway.AuthenticateAsync(email, WrongPassword, CancellationToken.None);
                Assert.Equal(AuthenticationFailure.InvalidCredentials, attempt.Failure);
            }

            var fifth = await _gateway.AuthenticateAsync(email, WrongPassword, CancellationToken.None);
            Assert.Equal(AuthenticationFailure.LockedOut, fifth.Failure);

            var afterLock = await _gateway.AuthenticateAsync(email, Password, CancellationToken.None);
            Assert.Equal(AuthenticationFailure.LockedOut, afterLock.Failure);
        }

        [Fact]
        public async Task Unknown_email_is_invalid_credentials_and_verifies_a_dummy_hash_once()
        {
            var result = await _gateway.AuthenticateAsync(Email.Create("nobody@example.com"), Password, CancellationToken.None);

            Assert.Equal(AuthenticationFailure.InvalidCredentials, result.Failure);
            Assert.Equal(1, _hasher.VerifyCalls);
        }

        [Fact]
        public async Task Disabled_account_is_not_enabled_and_verifies_a_dummy_hash_once()
        {
            await CreateAccountAsync("c@example.com", enabled: false);

            var result = await _gateway.AuthenticateAsync(Email.Create("c@example.com"), Password, CancellationToken.None);

            Assert.Equal(AuthenticationFailure.NotEnabled, result.Failure);
            Assert.Equal(1, _hasher.VerifyCalls);
        }

        [Fact]
        public async Task Locked_out_account_verifies_a_dummy_hash_once()
        {
            var account = await CreateAccountAsync("d@example.com");
            await _users.SetLockoutEndDateAsync(account, DateTimeOffset.UtcNow.AddMinutes(15));

            var result = await _gateway.AuthenticateAsync(Email.Create("d@example.com"), Password, CancellationToken.None);

            Assert.Equal(AuthenticationFailure.LockedOut, result.Failure);
            Assert.Equal(1, _hasher.VerifyCalls);
        }

        [Fact]
        public async Task A_concurrency_failure_while_counting_is_retried_so_the_failure_is_counted()
        {
            var account = await CreateAccountAsync("e@example.com");
            _users.FailNextAccessFailed = 1;

            var result = await _gateway.AuthenticateAsync(Email.Create("e@example.com"), WrongPassword, CancellationToken.None);

            Assert.Equal(AuthenticationFailure.InvalidCredentials, result.Failure);
            Assert.Equal(2, _users.AccessFailedCalls);
            var stored = await _users.FindByIdAsync(account.Id.ToString());
            Assert.Equal(1, stored!.AccessFailedCount);
        }

        [Fact]
        public async Task Counting_stops_after_three_attempts_and_still_returns_the_normal_failure()
        {
            await CreateAccountAsync("f@example.com");
            _users.FailNextAccessFailed = 10;

            var result = await _gateway.AuthenticateAsync(Email.Create("f@example.com"), WrongPassword, CancellationToken.None);

            Assert.Equal(AuthenticationFailure.InvalidCredentials, result.Failure);
            Assert.Equal(3, _users.AccessFailedCalls);
        }

        [Fact]
        public async Task A_real_lost_update_is_retried_on_a_reloaded_row()
        {
            var account = await CreateAccountAsync("g@example.com");
            var options = new DbContextOptionsBuilder<MahyarIdentityDbContext>()
                .UseInMemoryDatabase(_databaseName)
                .Options;

            // Load the account into the gateway's context, then change the same row through a second context.
            var loaded = await _users.FindByIdAsync(account.Id.ToString());
            Assert.NotNull(loaded);
            await using (var second = new MahyarIdentityDbContext(options))
            {
                var other = await second.Users.SingleAsync(u => u.Id == account.Id);
                other.AccessFailedCount = 2;
                other.ConcurrencyStamp = Guid.NewGuid().ToString();
                await second.SaveChangesAsync();
            }

            // A plain update on the stale instance must fail; if EF InMemory did not raise it this test would prove nothing.
            var stale = await _users.UpdateAsync(loaded!);
            Assert.False(stale.Succeeded);
            Assert.Contains(stale.Errors, e => e.Code == new IdentityErrorDescriber().ConcurrencyFailure().Code);

            var result = await _gateway.AuthenticateAsync(Email.Create("g@example.com"), WrongPassword, CancellationToken.None);

            Assert.Equal(AuthenticationFailure.InvalidCredentials, result.Failure);
            await using var check = new MahyarIdentityDbContext(options);
            var stored = await check.Users.SingleAsync(u => u.Id == account.Id);
            Assert.Equal(3, stored.AccessFailedCount);
        }

        private sealed class CountingHasher : IPasswordHasher<MahyarAccount>
        {
            private readonly PasswordHasher<MahyarAccount> _inner = new();

            public int VerifyCalls { get; private set; }

            public string HashPassword(MahyarAccount user, string password) => _inner.HashPassword(user, password);

            public PasswordVerificationResult VerifyHashedPassword(MahyarAccount user, string hashedPassword, string providedPassword)
            {
                VerifyCalls++;
                return _inner.VerifyHashedPassword(user, hashedPassword, providedPassword);
            }
        }

        /// <summary>UserManager whose AccessFailedAsync reports a concurrency failure for the first N calls (S1).</summary>
        private sealed class FlakyUserManager : UserManager<MahyarAccount>
        {
            public FlakyUserManager(
                IUserStore<MahyarAccount> store,
                IOptions<IdentityOptions> optionsAccessor,
                IPasswordHasher<MahyarAccount> passwordHasher,
                IEnumerable<IUserValidator<MahyarAccount>> userValidators,
                IEnumerable<IPasswordValidator<MahyarAccount>> passwordValidators,
                ILookupNormalizer keyNormalizer,
                IdentityErrorDescriber errors,
                IServiceProvider services,
                ILogger<UserManager<MahyarAccount>> logger)
                : base(store, optionsAccessor, passwordHasher, userValidators, passwordValidators, keyNormalizer, errors, services, logger)
            {
            }

            public int FailNextAccessFailed { get; set; }

            public int AccessFailedCalls { get; private set; }

            public override async Task<IdentityResult> AccessFailedAsync(MahyarAccount user)
            {
                AccessFailedCalls++;
                if (FailNextAccessFailed > 0)
                {
                    FailNextAccessFailed--;
                    return IdentityResult.Failed(new IdentityErrorDescriber().ConcurrencyFailure());
                }

                return await base.AccessFailedAsync(user);
            }
        }
    }
}
