using System;

namespace Mahyar.Application.Identity.Tokens
{
    /// <summary>A refresh token as returned to the caller once (ADR-002 point 5) and the UTC time at which it expires.</summary>
    public sealed record IssuedRefreshToken(string Token, DateTime ExpiresAtUtc);
}
