using Mahyar.Application.Identity;
using Mahyar.Domain.SharedKernel;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Mahyar.Infrastructure.Identity
{
    /// <summary>
    /// ASP.NET Core Identity implementation of <see cref="IAuthenticationGateway"/> used by UC-04 Login.
    /// Checks the password with lockout (ADR-002 points 4 and 7). Passwords are never logged
    /// or placed in exception messages.
    /// </summary>
    public sealed class AuthenticationGateway : IAuthenticationGateway
    {
        private const string ImplicitRole = "User";

        private const int MaxAccessFailedAttempts = 3;

        // Dummy hash (S2): computed once from a random value with the same hasher type, never matches a real password.
        private static readonly Lazy<string> DummyHash = new(() =>
            new PasswordHasher<MahyarAccount>().HashPassword(new MahyarAccount(), Guid.NewGuid().ToString("N")));

        private readonly UserManager<MahyarAccount> _userManager;
        private readonly IPasswordHasher<MahyarAccount> _passwordHasher;
        private readonly MahyarIdentityDbContext _dbContext;

        public AuthenticationGateway(
            UserManager<MahyarAccount> userManager,
            IPasswordHasher<MahyarAccount> passwordHasher,
            MahyarIdentityDbContext dbContext)
        {
            _userManager = userManager;
            _passwordHasher = passwordHasher;
            _dbContext = dbContext;
        }

        public async Task<AuthenticationResult> AuthenticateAsync(
            Email email,
            string password,
            CancellationToken cancellationToken)
        {
            var account = await _userManager.FindByEmailAsync(email.Value);
            if (account is null)
            {
                BurnHashTime(password);
                return AuthenticationResult.Failed(AuthenticationFailure.InvalidCredentials);
            }

            if (!account.IsEnabled)
            {
                BurnHashTime(password);
                return AuthenticationResult.Failed(AuthenticationFailure.NotEnabled);
            }

            if (await _userManager.IsLockedOutAsync(account))
            {
                BurnHashTime(password);
                return AuthenticationResult.Failed(AuthenticationFailure.LockedOut);
            }

            if (!await _userManager.CheckPasswordAsync(account, password))
            {
                account = await RecordAccessFailureAsync(account, cancellationToken);

                return await _userManager.IsLockedOutAsync(account)
                    ? AuthenticationResult.Failed(AuthenticationFailure.LockedOut)
                    : AuthenticationResult.Failed(AuthenticationFailure.InvalidCredentials);
            }

            await _userManager.ResetAccessFailedCountAsync(account);

            var storedRoles = await _userManager.GetRolesAsync(account);
            var roles = new List<string> { ImplicitRole };
            foreach (var role in storedRoles)
            {
                if (!roles.Contains(role, StringComparer.Ordinal))
                {
                    roles.Add(role);
                }
            }

            return AuthenticationResult.Success(UserId.From(account.DomainUserId), roles);
        }

        /// <summary>S2: spend about the same time as a real password check; the result is ignored.</summary>
        private void BurnHashTime(string password)
        {
            _passwordHasher.VerifyHashedPassword(new MahyarAccount(), DummyHash.Value, password);
        }

        /// <summary>
        /// S1: counts a failed attempt. A lost update (ConcurrencyFailure) is retried on a freshly read
        /// account row (reloaded from the database), at most <see cref="MaxAccessFailedAttempts"/> attempts in total. If all fail the
        /// caller still gets the normal failure result.
        /// </summary>
        private async Task<MahyarAccount> RecordAccessFailureAsync(MahyarAccount account, CancellationToken cancellationToken)
        {
            var current = account;
            for (var attempt = 1; attempt <= MaxAccessFailedAttempts; attempt++)
            {
                var result = await _userManager.AccessFailedAsync(current);
                if (result.Succeeded)
                {
                    return current;
                }

                if (attempt == MaxAccessFailedAttempts)
                {
                    break;
                }

                // FindByIdAsync would return the same tracked instance with the stale stamp, so reload the row.
                var entry = _dbContext.Entry(current);
                await entry.ReloadAsync(cancellationToken);
                if (entry.State == EntityState.Detached)
                {
                    break;
                }
            }

            return current;
        }
    }
}
