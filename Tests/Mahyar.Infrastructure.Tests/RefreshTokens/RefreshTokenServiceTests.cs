using System.Security.Cryptography;
using System.Text;
using Mahyar.Application.Identity.Tokens;
using Mahyar.Domain.SharedKernel;
using Mahyar.Infrastructure.Identity;
using Mahyar.Infrastructure.Identity.RefreshTokens;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Mahyar.Infrastructure.Tests.RefreshTokens
{
    /// <summary>Rules of <see cref="RefreshTokenService"/> (F53-F55, D43) on the EF Core InMemory provider. Each test gets its own database.</summary>
    public sealed class RefreshTokenServiceTests : IDisposable
    {
        private static readonly DateTimeOffset Start = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

        private readonly FakeTimeProvider _time = new(Start);
        private readonly ServiceProvider _provider;
        private readonly IServiceScope _scope;
        private readonly MahyarIdentityDbContext _db;
        private readonly UserManager<MahyarAccount> _users;
        private readonly RoleManager<IdentityRole<Guid>> _roles;
        private readonly IRefreshTokenService _service;

        public RefreshTokenServiceTests()
        {
            var services = new ServiceCollection();
            services.AddLogging();
            services.AddDbContext<MahyarIdentityDbContext>(options =>
                options.UseInMemoryDatabase(Guid.NewGuid().ToString()));
            services.AddIdentityCore<MahyarAccount>(options =>
                {
                    options.Lockout.MaxFailedAccessAttempts = 5;
                    options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
                    options.Lockout.AllowedForNewUsers = true;
                    options.User.RequireUniqueEmail = true;
                })
                .AddRoles<IdentityRole<Guid>>()
                .AddEntityFrameworkStores<MahyarIdentityDbContext>();
            services.AddSingleton<TimeProvider>(_time);
            services.AddSingleton(new RefreshTokenOptions());
            services.AddScoped<IRefreshTokenService, RefreshTokenService>();

            _provider = services.BuildServiceProvider();
            _scope = _provider.CreateScope();
            _db = _scope.ServiceProvider.GetRequiredService<MahyarIdentityDbContext>();
            _users = _scope.ServiceProvider.GetRequiredService<UserManager<MahyarAccount>>();
            _roles = _scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole<Guid>>>();
            _service = _scope.ServiceProvider.GetRequiredService<IRefreshTokenService>();
        }

        public void Dispose()
        {
            _scope.Dispose();
            _provider.Dispose();
        }

        /// <summary>Creates an enabled identity account with a Domain User id, and the given stored roles.</summary>
        private async Task<UserId> CreateAccountAsync(params string[] roles)
        {
            var domainUserId = Guid.NewGuid();
            var account = new MahyarAccount
            {
                Id = Guid.NewGuid(),
                DomainUserId = domainUserId,
                UserName = $"{domainUserId:N}@example.com",
                Email = $"{domainUserId:N}@example.com",
                IsEnabled = true
            };
            Assert.True((await _users.CreateAsync(account)).Succeeded);

            foreach (var role in roles)
            {
                if (!await _roles.RoleExistsAsync(role))
                {
                    Assert.True((await _roles.CreateAsync(new IdentityRole<Guid> { Id = Guid.NewGuid(), Name = role })).Succeeded);
                }

                Assert.True((await _users.AddToRoleAsync(account, role)).Succeeded);
            }

            return UserId.From(domainUserId);
        }

        private MahyarAccount AccountOf(UserId user) =>
            _db.Users.Single(account => account.DomainUserId == user.Value);

        private Task<IssuedRefreshToken> IssueAsync(UserId user) =>
            _service.IssueAsync(user, CancellationToken.None);

        private Task<RefreshTokenRotation> RotateAsync(string token) =>
            _service.RotateAsync(token, CancellationToken.None);

        private static void AssertFailure(RefreshTokenRotation rotation, RefreshTokenFailure expected)
        {
            Assert.False(rotation.Succeeded);
            Assert.Equal<RefreshTokenFailure?>(expected, rotation.Failure);
        }

        [Fact]
        public async Task Issued_token_is_stored_only_as_its_SHA256_hash()
        {
            var user = await CreateAccountAsync();

            var issued = await IssueAsync(user);

            var stored = Assert.Single(_db.RefreshTokens.ToList());
            var expectedHash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(issued.Token))).ToLowerInvariant();
            Assert.Equal(expectedHash, stored.TokenHash);
            Assert.NotEqual(issued.Token, stored.TokenHash);
        }

        [Fact]
        public async Task Rotation_returns_a_new_token_the_user_id_and_the_User_role()
        {
            var user = await CreateAccountAsync();
            var issued = await IssueAsync(user);

            var rotation = await RotateAsync(issued.Token);

            Assert.True(rotation.Succeeded);
            Assert.Equal<UserId?>(user, rotation.UserId);
            Assert.Contains("User", rotation.Roles);
            Assert.NotNull(rotation.NewToken);
            Assert.NotEqual(issued.Token, rotation.NewToken!.Token);
        }

        [Fact]
        public async Task Roles_are_the_stored_roles_plus_User_without_duplicates()
        {
            var user = await CreateAccountAsync("ContentAdministrator", "User");
            var issued = await IssueAsync(user);

            var rotation = await RotateAsync(issued.Token);

            Assert.True(rotation.Succeeded);
            Assert.Equal(2, rotation.Roles.Count);
            Assert.Contains("User", rotation.Roles);
            Assert.Contains("ContentAdministrator", rotation.Roles);
        }

        [Fact]
        public async Task Unknown_token_is_Invalid()
        {
            await CreateAccountAsync();

            var rotation = await RotateAsync("token-that-was-never-issued");

            AssertFailure(rotation, RefreshTokenFailure.Invalid);
        }

        [Fact]
        public async Task Rotating_a_consumed_token_revokes_the_family()
        {
            var user = await CreateAccountAsync();
            var first = await IssueAsync(user);
            var second = await RotateAsync(first.Token);
            Assert.True(second.Succeeded);
            Assert.NotNull(second.NewToken);

            var reuse = await RotateAsync(first.Token);
            AssertFailure(reuse, RefreshTokenFailure.ReuseDetected);

            var afterReuse = await RotateAsync(second.NewToken!.Token);
            AssertFailure(afterReuse, RefreshTokenFailure.Invalid);
        }

        [Fact]
        public async Task Token_is_Expired_after_30_days_without_rotation()
        {
            var user = await CreateAccountAsync();
            var issued = await IssueAsync(user);
            _time.Advance(TimeSpan.FromDays(30) + TimeSpan.FromSeconds(1));

            var rotation = await RotateAsync(issued.Token);

            AssertFailure(rotation, RefreshTokenFailure.Expired);
        }

        [Fact]
        public async Task Family_expires_after_90_days_even_when_rotated_every_29_days()
        {
            var user = await CreateAccountAsync();
            var token = (await IssueAsync(user)).Token;

            // rotations at days 29, 58 and 87 stay inside the sliding window and the 90-day family limit
            for (var day = 29; day <= 87; day += 29)
            {
                _time.Advance(TimeSpan.FromDays(29));
                var rotation = await RotateAsync(token);
                Assert.True(rotation.Succeeded, $"the rotation at day {day} should succeed");
                token = rotation.NewToken!.Token;
            }

            // day 116 is past the 90-day family limit
            _time.Advance(TimeSpan.FromDays(29));
            var expired = await RotateAsync(token);

            AssertFailure(expired, RefreshTokenFailure.Expired);
        }

        [Fact]
        public async Task Disabled_account_is_AccountUnavailable_and_its_family_is_revoked()
        {
            var user = await CreateAccountAsync();
            var issued = await IssueAsync(user);
            AccountOf(user).IsEnabled = false;
            await _db.SaveChangesAsync();

            var rotation = await RotateAsync(issued.Token);

            AssertFailure(rotation, RefreshTokenFailure.AccountUnavailable);
            Assert.All(_db.RefreshTokens.ToList(), token => Assert.NotNull(token.RevokedAtUtc));
        }

        [Fact]
        public async Task Locked_out_account_is_AccountUnavailable()
        {
            var user = await CreateAccountAsync();
            var issued = await IssueAsync(user);
            var account = AccountOf(user);
            Assert.True((await _users.SetLockoutEnabledAsync(account, true)).Succeeded);
            Assert.True((await _users.SetLockoutEndDateAsync(account, DateTimeOffset.UtcNow.AddHours(1))).Succeeded);

            var rotation = await RotateAsync(issued.Token);

            AssertFailure(rotation, RefreshTokenFailure.AccountUnavailable);

            // a lockout is temporary (anyone can cause one by sending wrong passwords): the session survives it
            Assert.True((await _users.SetLockoutEndDateAsync(account, null)).Succeeded);
            Assert.True((await RotateAsync(issued.Token)).Succeeded);
        }

        [Fact]
        public async Task RevokeAll_makes_every_token_of_the_account_Invalid_and_keeps_other_accounts_working()
        {
            var user = await CreateAccountAsync();
            var other = await CreateAccountAsync();
            var first = await IssueAsync(user);
            var second = await IssueAsync(user);
            var otherToken = await IssueAsync(other);

            await _service.RevokeAllAsync(user, CancellationToken.None);

            AssertFailure(await RotateAsync(first.Token), RefreshTokenFailure.Invalid);
            AssertFailure(await RotateAsync(second.Token), RefreshTokenFailure.Invalid);
            Assert.True((await RotateAsync(otherToken.Token)).Succeeded);
        }
    }
}
