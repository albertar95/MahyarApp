using Mahyar.Application.Common;
using Mahyar.Domain.SharedKernel;

namespace Mahyar.Application.Identity.PersonalData
{
    /// <summary>
    /// Identity data of the export (UC-55): the User, its profile and preferences, and the account's non-secret data.
    /// Deleting is a no-op here: UC-56 removes the account and the User itself as its last two steps.
    /// </summary>
    public sealed class IdentityPersonalDataSection : IPersonalDataSection
    {
        private readonly IUserRepository _users;
        private readonly IAccountDataReader _accounts;

        public IdentityPersonalDataSection(IUserRepository users, IAccountDataReader accounts)
        {
            _users = users;
            _accounts = accounts;
        }

        public string Name => "identity";

        public async Task<object> CollectAsync(UserId userId, CancellationToken cancellationToken)
        {
            var user = await _users.GetByIdAsync(userId, cancellationToken)
                ?? throw new NotFoundException("identity.user_not_found", "The user does not exist.");
            var account = await _accounts.ReadAsync(userId, cancellationToken);

            return new
            {
                UserId = userId.Value,
                Email = user.Email.Value,
                DisplayName = user.Profile.DisplayName.Value,
                user.Profile.Bio,
                user.Profile.AvatarUrl,
                Language = user.Preferences.Language.Code,
                Theme = user.Preferences.Theme.ToString(),
                user.Preferences.NotificationsEnabled,
                TimeZone = user.TimeZone.Value,
                user.DeletionRequestedAtUtc,
                user.ScheduledDeletionAtUtc,
                Account = account,
            };
        }

        public Task DeleteAsync(UserId userId, CancellationToken cancellationToken) => Task.CompletedTask;
    }
}
