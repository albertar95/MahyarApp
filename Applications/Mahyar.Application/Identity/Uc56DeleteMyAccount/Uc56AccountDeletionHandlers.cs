using Mahyar.Application.Common;
using Mahyar.Application.Identity.PersonalData;
using Mahyar.Application.Identity.Tokens;
using Mahyar.Domain.SharedKernel;

namespace Mahyar.Application.Identity.Uc56DeleteMyAccount
{
    /// <summary>The state of the caller's deletion request; both dates are null when none is pending.</summary>
    public sealed record AccountDeletionState(DateTime? RequestedAtUtc, DateTime? ScheduledAtUtc);

    public sealed record Uc56RequestAccountDeletionCommand(Guid UserId, string Password);

    /// <summary>
    /// UC-56 Delete My Account: after the password is checked again, marks the account as pending deletion and
    /// revokes all refresh tokens.
    /// </summary>
    public sealed class Uc56RequestAccountDeletionHandler : ICommandHandler<Uc56RequestAccountDeletionCommand, AccountDeletionState>
    {
        private readonly IUserRepository _users;
        private readonly IAuthenticationGateway _authentication;
        private readonly IRefreshTokenService _refreshTokens;
        private readonly IUnitOfWork _unitOfWork;
        private readonly TimeProvider _timeProvider;
        private readonly PersonalDataOptions _options;

        public Uc56RequestAccountDeletionHandler(
            IUserRepository users,
            IAuthenticationGateway authentication,
            IRefreshTokenService refreshTokens,
            IUnitOfWork unitOfWork,
            TimeProvider timeProvider,
            PersonalDataOptions options)
        {
            _users = users;
            _authentication = authentication;
            _refreshTokens = refreshTokens;
            _unitOfWork = unitOfWork;
            _timeProvider = timeProvider;
            _options = options;
        }

        public async Task<AccountDeletionState> HandleAsync(Uc56RequestAccountDeletionCommand command, CancellationToken cancellationToken)
        {
            var userId = UserId.From(command.UserId);
            var user = await _users.GetByIdAsync(userId, cancellationToken)
                ?? throw new NotFoundException("identity.user_not_found", "The user does not exist.");

            if (user.IsPendingDeletion)
                throw new ConflictException("identity.deletion_already_requested", "Deletion has already been requested.");

            // Same check as login, so wrong guesses count toward the lockout.
            var authentication = string.IsNullOrEmpty(command.Password)
                ? null
                : await _authentication.AuthenticateAsync(user.Email, command.Password, cancellationToken);
            if (authentication is null || !authentication.Succeeded || authentication.UserId != userId)
                throw new ValidationException("identity.invalid_password", "The password was not accepted.");

            // Revoke first: if this fails nothing has changed and the request can be repeated. The other order
            // could leave a pending account whose refresh tokens are never revoked.
            await _refreshTokens.RevokeAllAsync(userId, cancellationToken);

            user.RequestDeletion(_timeProvider.GetUtcNow().UtcDateTime, _options.DeletionGracePeriod);
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            return new AccountDeletionState(user.DeletionRequestedAtUtc, user.ScheduledDeletionAtUtc);
        }
    }

    public sealed record Uc56CancelAccountDeletionCommand(Guid UserId);

    /// <summary>UC-56: cancels a pending deletion during the grace period.</summary>
    public sealed class Uc56CancelAccountDeletionHandler : ICommandHandler<Uc56CancelAccountDeletionCommand, AccountDeletionState>
    {
        private readonly IUserRepository _users;
        private readonly IUnitOfWork _unitOfWork;
        private readonly TimeProvider _timeProvider;

        public Uc56CancelAccountDeletionHandler(IUserRepository users, IUnitOfWork unitOfWork, TimeProvider timeProvider)
        {
            _users = users;
            _unitOfWork = unitOfWork;
            _timeProvider = timeProvider;
        }

        public async Task<AccountDeletionState> HandleAsync(Uc56CancelAccountDeletionCommand command, CancellationToken cancellationToken)
        {
            var user = await _users.GetByIdAsync(UserId.From(command.UserId), cancellationToken)
                ?? throw new NotFoundException("identity.user_not_found", "The user does not exist.");

            var now = _timeProvider.GetUtcNow().UtcDateTime;
            if (!user.IsPendingDeletion || user.IsDueForDeletion(now))
                throw new ConflictException("identity.no_pending_deletion", "There is no deletion that can be cancelled.");

            user.CancelDeletion(now);
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            return new AccountDeletionState(null, null);
        }
    }

    public sealed record Uc56GetDeletionStateQuery(Guid UserId);

    /// <summary>UC-56: tells a client whether deletion is pending and when it happens.</summary>
    public sealed class Uc56GetDeletionStateHandler : IQueryHandler<Uc56GetDeletionStateQuery, AccountDeletionState>
    {
        private readonly IUserRepository _users;

        public Uc56GetDeletionStateHandler(IUserRepository users)
        {
            _users = users;
        }

        public async Task<AccountDeletionState> HandleAsync(Uc56GetDeletionStateQuery query, CancellationToken cancellationToken)
        {
            var user = await _users.GetByIdAsync(UserId.From(query.UserId), cancellationToken)
                ?? throw new NotFoundException("identity.user_not_found", "The user does not exist.");

            return new AccountDeletionState(user.DeletionRequestedAtUtc, user.ScheduledDeletionAtUtc);
        }
    }
}
