using System;

namespace Mahyar.Application.Identity.Uc04Login
{
    /// <summary>Outcome of UC-04 Login: the access token issued to the caller.</summary>
    public sealed record Uc04LoginResult(string AccessToken, DateTime ExpiresAtUtc, string TokenType);
}
