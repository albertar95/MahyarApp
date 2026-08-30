using System.Collections.Generic;
using Mahyar.Domain.Common;
using Mahyar.Domain.SharedKernel;

namespace Mahyar.Domain.Identity
{
    public enum Theme
    {
        System = 0,
        Light = 1,
        Dark = 2
    }

    /// <summary>
    /// Customization settings covered by UC-03 (Update User Preferences):
    /// language, theme and whether notifications are allowed at all.
    /// Fine-grained notification scheduling belongs to the Notification context.
    /// </summary>
    public sealed class UserPreferences : ValueObject
    {
        public Language Language { get; }
        public Theme Theme { get; }
        public bool NotificationsEnabled { get; }

        private UserPreferences(Language language, Theme theme, bool notificationsEnabled)
        {
            Language = language;
            Theme = theme;
            NotificationsEnabled = notificationsEnabled;
        }

        public static UserPreferences Create(Language language, Theme theme, bool notificationsEnabled)
        {
            return new UserPreferences(language, theme, notificationsEnabled);
        }

        public static UserPreferences Default(Language language) =>
            new(language, Theme.System, notificationsEnabled: true);

        protected override IEnumerable<object?> GetEqualityComponents()
        {
            yield return Language;
            yield return Theme;
            yield return NotificationsEnabled;
        }
    }
}
