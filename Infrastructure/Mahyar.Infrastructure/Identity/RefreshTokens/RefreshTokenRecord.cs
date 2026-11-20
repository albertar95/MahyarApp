namespace Mahyar.Infrastructure.Identity.RefreshTokens
{
    /// <summary>
    /// Stored refresh token (ADR-002 point 5, F53). Only the SHA-256 hash of the token is stored, never the raw value.
    /// Tokens of one sign-in share a <see cref="FamilyId"/>; a consumed token presented again revokes the whole family.
    /// </summary>
    public sealed class RefreshTokenRecord
    {
        public Guid Id { get; set; }

        /// <summary>Id of the identity account (<see cref="MahyarAccount"/>) that owns the token.</summary>
        public Guid AccountId { get; set; }

        public Guid FamilyId { get; set; }

        /// <summary>64 lower-case hex characters: SHA-256 of the raw token.</summary>
        public string TokenHash { get; set; } = "";

        public DateTime CreatedAtUtc { get; set; }

        /// <summary>Sliding expiry of this token (ADR-002 point 7: 30 days, proposed).</summary>
        public DateTime ExpiresAtUtc { get; set; }

        /// <summary>Absolute expiry of the family (ADR-002 point 7: 90 days, proposed).</summary>
        public DateTime FamilyExpiresAtUtc { get; set; }

        /// <summary>Set when the token has been rotated; presenting it again is reuse.</summary>
        public DateTime? ConsumedAtUtc { get; set; }

        public DateTime? RevokedAtUtc { get; set; }

        /// <summary>Concurrency token; set to a new value on every change.</summary>
        public Guid ConcurrencyStamp { get; set; }
    }
}
