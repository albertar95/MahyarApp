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

        /// <summary>UTC time the account was created (disabled). Used to find abandoned registrations (ADR-002 point 3).</summary>
        public DateTime CreatedAtUtc { get; set; }

        /// <summary>UTC time the account was first enabled; null while it has never been enabled.</summary>
        public DateTime? EnabledAtUtc { get; set; }
    }
}
