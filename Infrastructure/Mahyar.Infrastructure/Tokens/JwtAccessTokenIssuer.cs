using System.Security.Claims;
using System.Text;
using Mahyar.Application.Identity;
using Mahyar.Domain.SharedKernel;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace Mahyar.Infrastructure.Tokens
{
    /// <summary>
    /// Issues HMAC-SHA256 signed JWT access tokens (ADR-002 point 5). Claims are limited to
    /// sub (UserId), role and the timing claims iat, nbf, exp and jti; no email or name.
    /// The token and the signing key are never logged.
    /// </summary>
    public sealed class JwtAccessTokenIssuer : IAccessTokenIssuer
    {
        private readonly JwtOptions _options;
        private readonly TimeProvider _timeProvider;
        private readonly SigningCredentials _signingCredentials;
        private readonly JsonWebTokenHandler _handler = new();

        public JwtAccessTokenIssuer(JwtOptions options, TimeProvider timeProvider)
        {
            ArgumentNullException.ThrowIfNull(options);
            ArgumentNullException.ThrowIfNull(timeProvider);

            options.Validate();

            _options = options;
            _timeProvider = timeProvider;
            _signingCredentials = new SigningCredentials(
                new SymmetricSecurityKey(Encoding.UTF8.GetBytes(options.SigningKey)),
                SecurityAlgorithms.HmacSha256);
        }

        public AccessToken Issue(UserId userId, IReadOnlyCollection<string> roles)
        {
            ArgumentNullException.ThrowIfNull(roles);

            var now = _timeProvider.GetUtcNow().UtcDateTime;
            var expires = now.Add(_options.AccessTokenLifetime);

            var claims = new List<Claim>
            {
                new("sub", userId.Value.ToString()),
                new("jti", Guid.NewGuid().ToString())
            };

            foreach (var role in roles.Distinct(StringComparer.Ordinal))
            {
                claims.Add(new Claim("role", role));
            }

            var descriptor = new SecurityTokenDescriptor
            {
                Issuer = _options.Issuer,
                Audience = _options.Audience,
                Subject = new ClaimsIdentity(claims),
                IssuedAt = now,
                NotBefore = now,
                Expires = expires,
                SigningCredentials = _signingCredentials
            };

            return new AccessToken(_handler.CreateToken(descriptor), expires);
        }
    }
}
