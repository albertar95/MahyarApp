using System;

namespace Mahyar.Application.Identity.Tokens
{
    /// <summary>Outcome of refreshing: a new access token and the rotated refresh token (ADR-002 point 5).</summary>
    public sealed record RefreshAccessTokenResult(string AccessToken, DateTime ExpiresAtUtc, string TokenType, string RefreshToken, DateTime RefreshTokenExpiresAtUtc);
}
