using Microsoft.AspNetCore.Identity;

namespace Mahyar.Infrastructure.Identity
{
    /// <summary>
    /// Identity account (ADR-002). Linked to the Domain User only by <see cref="DomainUserId"/>;
    /// it holds no profile data.
    /// </summary>
    public sealed class MahyarAccount : IdentityUser<Guid>
    {
        public Guid DomainUserId { get; set; }

        public bool IsEnabled { get; set; }
    }
}
