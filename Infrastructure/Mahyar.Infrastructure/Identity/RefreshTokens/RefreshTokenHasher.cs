using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.WebUtilities;

namespace Mahyar.Infrastructure.Identity.RefreshTokens
{
    /// <summary>Creates raw refresh tokens and hashes them for storage (ADR-002 point 5, F54). Raw tokens are never stored or logged.</summary>
    internal static class RefreshTokenHasher
    {
        private const int TokenBytes = 32;

        /// <summary>32 random bytes, Base64Url without padding.</summary>
        public static string NewToken() =>
            WebEncoders.Base64UrlEncode(RandomNumberGenerator.GetBytes(TokenBytes));

        /// <summary>SHA-256 of the UTF-8 token as 64 lower-case hex characters.</summary>
        public static string Hash(string token) =>
            Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token))).ToLowerInvariant();
    }
}
