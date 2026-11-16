using Mahyar.Application.Identity;
using Mahyar.Domain.SharedKernel;
using Microsoft.AspNetCore.Identity;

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

        private readonly UserManager<MahyarAccount> _userManager;

        public AuthenticationGateway(UserManager<MahyarAccount> userManager)
        {
            _userManager = userManager;
        }

        public async Task<AuthenticationResult> AuthenticateAsync(
            Email email,
            string password,
            CancellationToken cancellationToken)
        {
            var account = await _userManager.FindByEmailAsync(email.Value);
            if (account is null)
            {
                return AuthenticationResult.Failed(AuthenticationFailure.InvalidCredentials);
            }

            if (!account.IsEnabled)
            {
                return AuthenticationResult.Failed(AuthenticationFailure.NotEnabled);
            }

            if (await _userManager.IsLockedOutAsync(account))
            {
                return AuthenticationResult.Failed(AuthenticationFailure.LockedOut);
            }

            if (!await _userManager.CheckPasswordAsync(account, password))
            {
                await _userManager.AccessFailedAsync(account);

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
    }
}
