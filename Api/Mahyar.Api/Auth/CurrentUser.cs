using System.Security.Claims;
using Mahyar.Application.Common;

namespace Mahyar.Api.Auth
{
    /// <summary>Reads the caller's UserId from the "sub" claim (ADR-003 point 5). Handlers never read the HTTP context.</summary>
    public static class CurrentUser
    {
        /// <summary>Returns the UserId in the "sub" claim; throws AuthenticationFailedException (401) when it is missing or not a Guid.</summary>
        public static Guid GetUserId(this ClaimsPrincipal user)
        {
            ArgumentNullException.ThrowIfNull(user);

            var value = user.FindFirst("sub")?.Value;
            if (!Guid.TryParse(value, out var userId))
            {
                throw new AuthenticationFailedException("auth.unauthenticated", "Authentication is required.");
            }

            return userId;
        }
    }
}
