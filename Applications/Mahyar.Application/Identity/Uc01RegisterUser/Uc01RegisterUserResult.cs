using System;

namespace Mahyar.Application.Identity.Uc01RegisterUser
{
    /// <summary>UC-01 Register User: the id of the new user.</summary>
    public sealed record Uc01RegisterUserResult(Guid UserId);
}
