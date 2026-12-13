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

        /// <summary>UC-56: when deletion was requested; null while no deletion is pending.</summary>
        public DateTime? DeletionRequestedAtUtc { get; private set; }

        /// <summary>UC-56: when the grace period ends and the data is deleted; null while no deletion is pending.</summary>
        public DateTime? ScheduledDeletionAtUtc { get; private set; }

        public bool IsPendingDeletion => ScheduledDeletionAtUtc is not null;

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

        /// <summary>UC-55 — Export My Data: records that an export was asked for. Exporting changes no data.</summary>
        public void RequestDataExport()
        {
            RaiseDomainEvent(new UserDataExportRequested(Id));
        }

        /// <summary>UC-56 — Delete My Account: marks the account as pending deletion (soft delete).</summary>
        public void RequestDeletion(DateTime requestedAtUtc, TimeSpan gracePeriod)
        {
            if (IsPendingDeletion)
                throw new InvalidOperationException("Deletion of this account has already been requested.");

            if (gracePeriod <= TimeSpan.Zero)
                throw new ArgumentOutOfRangeException(nameof(gracePeriod), gracePeriod, "The grace period must be positive.");

            DeletionRequestedAtUtc = requestedAtUtc;
            ScheduledDeletionAtUtc = requestedAtUtc + gracePeriod;

            RaiseDomainEvent(new UserDeletionRequested(Id));
        }

        /// <summary>UC-56: cancels a pending deletion. Not possible once the grace period has ended.</summary>
        public void CancelDeletion(DateTime nowUtc)
        {
            if (!IsPendingDeletion)
                throw new InvalidOperationException("No deletion of this account is pending.");

            if (IsDueForDeletion(nowUtc))
                throw new InvalidOperationException("The grace period has ended.");

            DeletionRequestedAtUtc = null;
            ScheduledDeletionAtUtc = null;
        }

        public bool IsDueForDeletion(DateTime nowUtc) =>
            ScheduledDeletionAtUtc is { } scheduled && nowUtc >= scheduled;

        /// <summary>
        /// UC-56: called when every other piece of the user's data is gone, just before the User itself is removed.
        /// </summary>
        public void MarkDeleted(DateTime nowUtc)
        {
            if (!IsDueForDeletion(nowUtc))
                throw new InvalidOperationException("The account is not due for deletion.");

            RaiseDomainEvent(new UserDeleted(Id));
        }

        public void ChangeTimeZone(TimeZoneId timeZone)
        {
            TimeZone = timeZone;
        }
    }
}
