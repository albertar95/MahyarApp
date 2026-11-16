using System;
using System.Collections.Generic;
using Mahyar.Domain.SharedKernel;

namespace Mahyar.Application.Identity
{
    /// <summary>Outcome of <see cref="IAuthenticationGateway.AuthenticateAsync"/>.</summary>
    public sealed record AuthenticationResult(bool Succeeded, UserId? UserId, IReadOnlyCollection<string> Roles, AuthenticationFailure? Failure)
    {
        public static AuthenticationResult Success(UserId userId, IReadOnlyCollection<string> roles) =>
            new(true, userId, roles, null);

        public static AuthenticationResult Failed(AuthenticationFailure failure) =>
            new(false, null, Array.Empty<string>(), failure);
    }
}
