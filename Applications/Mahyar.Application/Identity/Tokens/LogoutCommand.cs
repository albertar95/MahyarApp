using System;

namespace Mahyar.Application.Identity.Tokens
{
    /// <summary>Logout of the calling user (F48): the user id comes from the authenticated caller.</summary>
    public sealed record LogoutCommand(Guid UserId);
}
