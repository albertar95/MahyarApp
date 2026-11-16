using Mahyar.Domain.Common;
using Mahyar.Domain.Identity.Events;
using Mahyar.Domain.SharedKernel;

namespace Mahyar.Domain.Identity
{
    /// <summary>
    /// Aggregate root for a Mahyar user identity.
    ///
    /// Deliberately excludes any authentication concerns (passwords, tokens, external
    /// provider details): UC-04 (Login) is explicit that "Domain logic must not contain
    /// password handling" - that belongs to the Identity infrastructure, not this
    /// Domain aggregate.
    /// </summary>
    public sealed class User : AggregateRoot<UserId>
    {
        public Email Email { get; private set; }
        public TimeZoneId TimeZone { get; private set; }
        public UserPreferences Preferences { get; private set; }
        public UserProfile Profile { get; private set; }

        // EF Core materialisation only.
        private User()
            : base(default)
        {
            Email = null!;
            TimeZone = null!;
            Preferences = null!;
            Profile = null!;
        }

        private User(
            UserId id,
            Email email,
            TimeZoneId timeZone,
            UserPreferences preferences,
            UserProfile profile)
            : base(id)
        {
            Email = email;
            TimeZone = timeZone;
            Preferences = preferences;
            Profile = profile;
        }

        /// <summary>UC-01 — Register User.</summary>
        public static User Register(
            UserId id,
            Email email,
            DisplayName displayName,
            Language language,
            TimeZoneId timeZone)
        {
            var preferences = UserPreferences.Default(language);
            var profile = new UserProfile(id, displayName, bio: null, avatarUrl: null);

            var user = new User(id, email, timeZone, preferences, profile);

            user.RaiseDomainEvent(new UserRegistered(id, email, language));

            return user;
        }

        /// <summary>UC-02 — Update User Profile.</summary>
        public void UpdateProfile(DisplayName displayName, string? bio, string? avatarUrl)
        {
            Profile.Update(displayName, bio, avatarUrl);

            RaiseDomainEvent(new UserProfileUpdated(Id));
        }

        /// <summary>UC-03 — Update User Preferences.</summary>
        public void UpdatePreferences(Language language, Theme theme, bool notificationsEnabled)
        {
            Preferences = UserPreferences.Create(language, theme, notificationsEnabled);

            RaiseDomainEvent(new UserPreferencesUpdated(Id));
        }

        public void ChangeTimeZone(TimeZoneId timeZone)
        {
            TimeZone = timeZone;
        }
    }
}
