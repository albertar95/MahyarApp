using System.Threading;
using System.Threading.Tasks;
using Mahyar.Domain.SharedKernel;

namespace Mahyar.Application.Identity.Tokens
{
    /// <summary>
    /// Port for refresh tokens (ADR-002 point 5): opaque random values stored only as hashes, rotated on every use,
    /// and revoked as a family when a used token is presented again. Implemented in Mahyar.Infrastructure.
    /// </summary>
    public interface IRefreshTokenService
    {
        /// <summary>Issues the first refresh token of a new family for the user (used by login).</summary>
        Task<IssuedRefreshToken> IssueAsync(UserId userId, CancellationToken cancellationToken);

        /// <summary>Consumes the presented token and returns a new one in the same family, or the reason it was refused.</summary>
        Task<RefreshTokenRotation> RotateAsync(string refreshToken, CancellationToken cancellationToken);

        /// <summary>Revokes every refresh token of the user (logout, F48).</summary>
        Task RevokeAllAsync(UserId userId, CancellationToken cancellationToken);
    }
}
