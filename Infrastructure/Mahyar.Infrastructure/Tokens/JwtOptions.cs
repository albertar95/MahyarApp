using System.Text;

namespace Mahyar.Infrastructure.Tokens
{
    /// <summary>
    /// Settings for JWT access tokens (ADR-002 points 5 and 7). The signing key comes from
    /// configuration or user-secrets and must never be written in code.
    /// </summary>
    public sealed class JwtOptions
    {
        private const int MinimumSigningKeyBytes = 32;

        public string Issuer { get; set; } = "";

        public string Audience { get; set; } = "";

        public string SigningKey { get; set; } = "";

        public TimeSpan AccessTokenLifetime { get; set; } = TimeSpan.FromMinutes(15);

        /// <summary>Throws <see cref="InvalidOperationException"/> naming the first invalid field. The message never contains the key.</summary>
        public void Validate()
        {
            if (string.IsNullOrWhiteSpace(Issuer))
            {
                throw Invalid(nameof(Issuer));
            }

            if (string.IsNullOrWhiteSpace(Audience))
            {
                throw Invalid(nameof(Audience));
            }

            if (SigningKey is null || Encoding.UTF8.GetByteCount(SigningKey) < MinimumSigningKeyBytes)
            {
                throw Invalid(nameof(SigningKey));
            }

            if (AccessTokenLifetime <= TimeSpan.Zero)
            {
                throw Invalid(nameof(AccessTokenLifetime));
            }
        }

        private static InvalidOperationException Invalid(string field) =>
            new("JWT options are invalid: " + field + ".");
    }
}
