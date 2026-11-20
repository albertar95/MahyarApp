using System;

namespace Mahyar.Application.Identity.Uc03UpdatePreferences
{
    /// <summary>UC-03 Update User Preferences: input as received from the caller (raw values).</summary>
    public sealed record Uc03UpdatePreferencesCommand(Guid UserId, string Language, string Theme, bool NotificationsEnabled);
}
