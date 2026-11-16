using System;
using System.Collections.Generic;
using Mahyar.Domain.SharedKernel;

namespace Mahyar.Application.Identity.Tokens
{
    /// <summary>Outcome of <see cref="IRefreshTokenService.RotateAsync"/> (ADR-002 point 5).</summary>
    public sealed record RefreshTokenRotation(bool Succeeded, UserId? UserId, IReadOnlyCollection<string> Roles, IssuedRefreshToken? NewToken, RefreshTokenFailure? Failure)
    {
        public static RefreshTokenRotation Success(UserId userId, IReadOnlyCollection<string> roles, IssuedRefreshToken newToken) =>
            new(true, userId, roles, newToken, null);

        public static RefreshTokenRotation Failed(RefreshTokenFailure failure) =>
            new(false, null, Array.Empty<string>(), null, failure);
    }
}
