using System;

namespace Mahyar.Application.Identity.Uc03UpdatePreferences
{
    /// <summary>UC-03 Update User Preferences: the user's preferences as they are after the update.</summary>
    public sealed record Uc03UpdatePreferencesResult(Guid UserId, string Language, string Theme, bool NotificationsEnabled);
}
