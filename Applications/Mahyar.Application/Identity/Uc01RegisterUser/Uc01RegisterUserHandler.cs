using System;
using System.Threading;
using System.Threading.Tasks;
using Mahyar.Application.Common;
using Mahyar.Domain.Identity;
using Mahyar.Domain.SharedKernel;

namespace Mahyar.Application.Identity.Uc01RegisterUser
{
    /// <summary>UC-01 Register User (ADR-002 point 3). Orchestration only; business rules stay in the Domain.</summary>
    public sealed class Uc01RegisterUserHandler : ICommandHandler<Uc01RegisterUserCommand, Uc01RegisterUserResult>
    {
        private readonly IUserRepository _users;
        private readonly IAccountGateway _accounts;
        private readonly IUnitOfWork _unitOfWork;

        public Uc01RegisterUserHandler(IUserRepository users, IAccountGateway accounts, IUnitOfWork unitOfWork)
        {
            _users = users;
            _accounts = accounts;
            _unitOfWork = unitOfWork;
        }

        public async Task<Uc01RegisterUserResult> HandleAsync(Uc01RegisterUserCommand command, CancellationToken cancellationToken)
        {
            // (a) build the value objects; invalid input fails here with no side effects
            var email = Email.Create(command.Email);
            var displayName = DisplayName.Create(command.DisplayName);
            var language = Language.Create(command.Language);
            var timeZone = TimeZoneId.Create(command.TimeZone);

            // (b) reject an existing email
            if (await _users.ExistsByEmailAsync(email, cancellationToken))
                throw new ConflictException("identity.account_exists", "An account with this email already exists.");

            // (c) generate the id
            var userId = UserId.New();

            // (d) create the identity account disabled
            var creation = await _accounts.CreateDisabledAccountAsync(userId, email, command.Password, cancellationToken);
            if (!creation.Succeeded)
                ThrowCreationFailure(creation);

            User? user = null;
            try
            {
                // (e) register the Domain user and save it
                user = User.Register(userId, email, displayName, language, timeZone);
                _users.Add(user);
                await _unitOfWork.SaveChangesAsync(cancellationToken);

                // (f) enable the identity account
                await _accounts.EnableAccountAsync(userId, cancellationToken);
            }
            catch
            {
                // (g) compensation removes the User and the identity account; a failed clean-up is swallowed
                // and left to the periodic clean-up (ADR-002 point 3, S3)
                if (user is not null)
                {
                    try
                    {
                        _users.Remove(user);
                        await _unitOfWork.SaveChangesAsync(CancellationToken.None);
                    }
                    catch
                    {
                        // swallowed by design
                    }
                }

                try
                {
                    await _accounts.DeleteAccountAsync(userId, CancellationToken.None);
                }
                catch
                {
                    // swallowed by design
                }

                throw;
            }

            return new Uc01RegisterUserResult(userId.Value);
        }

        private static void ThrowCreationFailure(AccountCreationResult creation)
        {
            switch (creation.Failure)
            {
                case AccountCreationFailure.DuplicateEmail:
                    throw new ConflictException("identity.account_exists", "An account with this email already exists.");

                case AccountCreationFailure.PasswordRejected:
                    throw new ValidationException("identity.password_rejected", "The password does not meet the password policy.");

                default:
                    // ProviderUnavailable, and a failure with no value (decision F19): treated the same way.
                    throw new IdentityProviderUnavailableException("The identity provider could not create the account.");
            }
        }
    }
}
