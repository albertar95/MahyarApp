using System;

namespace Mahyar.Application.Identity
{
    /// <summary>
    /// The external identity provider could not be reached. UC-01: registration cannot be completed.
    /// </summary>
    public sealed class IdentityProviderUnavailableException : Exception
    {
        public IdentityProviderUnavailableException(string message)
            : base(message)
        {
        }
    }
}
