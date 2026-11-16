using System;

namespace Mahyar.Application.Identity
{
    /// <summary>A signed access token and the UTC time at which it expires (ADR-002 point 5).</summary>
    public sealed record AccessToken(string Value, DateTime ExpiresAtUtc);
}
