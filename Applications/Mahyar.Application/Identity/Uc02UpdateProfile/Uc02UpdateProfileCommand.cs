using System;

namespace Mahyar.Application.Identity.Uc02UpdateProfile
{
    /// <summary>UC-02 Update User Profile: input as received from the caller (raw values).</summary>
    public sealed record Uc02UpdateProfileCommand(Guid UserId, string DisplayName, string? Bio, string? AvatarUrl);
}
