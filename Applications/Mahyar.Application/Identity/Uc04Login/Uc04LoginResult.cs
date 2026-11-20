using System;

namespace Mahyar.Application.Identity.Uc04Login
{
    /// <summary>Outcome of UC-04 Login: the access token and the refresh token issued to the caller (ADR-002 point 5).</summary>
    public sealed record Uc04LoginResult(string AccessToken, DateTime ExpiresAtUtc, string TokenType, string RefreshToken, DateTime RefreshTokenExpiresAtUtc);
}
