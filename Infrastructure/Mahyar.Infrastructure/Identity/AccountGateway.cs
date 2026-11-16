using Mahyar.Application.Identity;
using Mahyar.Domain.SharedKernel;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace Mahyar.Infrastructure.Identity
{
    /// <summary>
    /// ASP.NET Core Identity implementation of <see cref="IAccountGateway"/> used by UC-01 Register User.
    /// Per ADR-002 the account is created disabled, enabled after the Domain User is saved,
    /// and deleted as compensation when a later step fails. Passwords are never logged
    /// or placed in exception messages.
    /// </summary>
    public sealed class AccountGateway : IAccountGateway
    {
        private readonly UserManager<MahyarAccount> _userManager;

        public AccountGateway(UserManager<MahyarAccount> userManager)
        {
            _userManager = userManager;
        }

        public async Task<AccountCreationResult> CreateDisabledAccountAsync(
            UserId userId,
            Email email,
            string password,
            CancellationToken cancellationToken)
        {
            var account = new MahyarAccount
            {
                Id = Guid.NewGuid(),
                DomainUserId = userId.Value,
                UserName = email.Value,
                Email = email.Value,
                IsEnabled = false
            };

            IdentityResult result;
            try
            {
                result = await _userManager.CreateAsync(account, password);
            }
            catch (DbUpdateException)
            {
                return AccountCreationResult.Failed(AccountCreationFailure.ProviderUnavailable);
            }
            catch (SqlException)
            {
                return AccountCreationResult.Failed(AccountCreationFailure.ProviderUnavailable);
            }

            if (result.Succeeded)
            {
                return AccountCreationResult.Success();
            }

            return AccountCreationResult.Failed(MapFailure(result.Errors));
        }

        public async Task EnableAccountAsync(UserId userId, CancellationToken cancellationToken)
        {
            var account = await FindByDomainUserIdAsync(userId, cancellationToken);
            if (account is null)
            {
                throw new InvalidOperationException("The identity account could not be enabled.");
            }

            account.IsEnabled = true;
            var result = await _userManager.UpdateAsync(account);
            if (!result.Succeeded)
            {
                throw new InvalidOperationException("The identity account could not be enabled.");
            }
        }

        public async Task DeleteAccountAsync(UserId userId, CancellationToken cancellationToken)
        {
            var account = await FindByDomainUserIdAsync(userId, cancellationToken);
            if (account is null)
            {
                return;
            }

            var result = await _userManager.DeleteAsync(account);
            if (!result.Succeeded)
            {
                throw new InvalidOperationException("The identity account could not be deleted.");
            }
        }

        private Task<MahyarAccount?> FindByDomainUserIdAsync(UserId userId, CancellationToken cancellationToken)
        {
            var domainUserId = userId.Value;
            return _userManager.Users.FirstOrDefaultAsync(
                account => account.DomainUserId == domainUserId,
                cancellationToken);
        }

        private static AccountCreationFailure MapFailure(IEnumerable<IdentityError> errors)
        {
            var codes = errors.Select(error => error.Code).ToList();

            if (codes.Any(code => code == "DuplicateUserName" || code == "DuplicateEmail"))
            {
                return AccountCreationFailure.DuplicateEmail;
            }

            if (codes.Any(code => code.StartsWith("Password", StringComparison.Ordinal)))
            {
                return AccountCreationFailure.PasswordRejected;
            }

            return AccountCreationFailure.ProviderUnavailable;
        }
    }
}
