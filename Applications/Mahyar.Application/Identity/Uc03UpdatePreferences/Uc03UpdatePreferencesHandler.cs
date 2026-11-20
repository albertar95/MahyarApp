using System;
using System.Threading;
using System.Threading.Tasks;
using Mahyar.Application.Common;
using Mahyar.Domain.Identity;
using Mahyar.Domain.SharedKernel;

namespace Mahyar.Application.Identity.Uc03UpdatePreferences
{
    /// <summary>UC-03 Update User Preferences. Orchestration only; business rules stay in the Domain.</summary>
    public sealed class Uc03UpdatePreferencesHandler : ICommandHandler<Uc03UpdatePreferencesCommand, Uc03UpdatePreferencesResult>
    {
        private readonly IUserRepository _users;
        private readonly IUnitOfWork _unitOfWork;

        public Uc03UpdatePreferencesHandler(IUserRepository users, IUnitOfWork unitOfWork)
        {
            _users = users;
            _unitOfWork = unitOfWork;
        }

        public async Task<Uc03UpdatePreferencesResult> HandleAsync(Uc03UpdatePreferencesCommand command, CancellationToken cancellationToken)
        {
            // (a) build the value objects; invalid input fails here with no side effects
            var language = Language.Create(command.Language);
            var theme = ParseTheme(command.Theme);

            // (b) load the user; a missing user is not found
            var user = await _users.GetByIdAsync(UserId.From(command.UserId), cancellationToken);

            if (user is null)
                throw new NotFoundException("identity.user_not_found", "The user was not found.");

            // (c) replace the preferences; all three values are required
            user.UpdatePreferences(language, theme, command.NotificationsEnabled);

            // (d) save the changes
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            // (e) return the preferences as they now are
            return new Uc03UpdatePreferencesResult(
                user.Id.Value,
                user.Preferences.Language.Code,
                user.Preferences.Theme.ToString(),
                user.Preferences.NotificationsEnabled);
        }

        private static Theme ParseTheme(string value)
        {
            if (Enum.TryParse<Theme>(value, ignoreCase: true, out var theme) && Enum.IsDefined(theme))
                return theme;

            throw new ValidationException("identity.invalid_theme", "The theme is not valid.");
        }
    }
}
