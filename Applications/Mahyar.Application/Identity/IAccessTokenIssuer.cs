using System.Collections.Generic;
using Mahyar.Domain.SharedKernel;

namespace Mahyar.Application.Identity
{
    /// <summary>
    /// Port that issues a JWT access token for an authenticated user (ADR-002 point 5). Implemented in Mahyar.Infrastructure.
    /// </summary>
    public interface IAccessTokenIssuer
    {
        AccessToken Issue(UserId userId, IReadOnlyCollection<string> roles);
    }
}
