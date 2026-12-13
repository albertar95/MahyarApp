using Mahyar.Domain.Common;
using Mahyar.Domain.SharedKernel;

namespace Mahyar.Domain.Identity.Events
{
    // UC-01 Register User
    public sealed record UserRegistered(UserId UserId, Email Email, Language Language) : DomainEvent;

    // UC-02 Update User Profile
    public sealed record UserProfileUpdated(UserId UserId) : DomainEvent;

    // UC-03 Update User Preferences
    public sealed record UserPreferencesUpdated(UserId UserId) : DomainEvent;

    // UC-55 Export My Data
    public sealed record UserDataExportRequested(UserId UserId) : DomainEvent;

    // UC-56 Delete My Account
    public sealed record UserDeletionRequested(UserId UserId) : DomainEvent;

    // UC-56 Delete My Account
    public sealed record UserDeleted(UserId UserId) : DomainEvent;
}
