using System;

namespace Mahyar.Application.Identity.Uc02UpdateProfile
{
    /// <summary>UC-02 Update User Profile: the user's profile as it is after the update.</summary>
    public sealed record Uc02UpdateProfileResult(Guid UserId, string DisplayName, string? Bio, string? AvatarUrl);
}
