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
}
