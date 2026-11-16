using System.Text;
using Mahyar.Domain.SharedKernel;
using Mahyar.Infrastructure.Tokens;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace Mahyar.Infrastructure.Tests.Tokens
{
    public sealed class JwtAccessTokenIssuerTests
    {
        // Obviously fake key for tests only (40 bytes).
        private const string FakeKey = "test-only-fake-signing-key-0123456789-abc";
        private const string Issuer = "test-issuer";
        private const string Audience = "test-audience";

        private static readonly DateTimeOffset FixedNow = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

        private sealed class FixedTimeProvider : TimeProvider
        {
            private readonly DateTimeOffset _now;

            public FixedTimeProvider(DateTimeOffset now) => _now = now;

            public override DateTimeOffset GetUtcNow() => _now;
        }

        private static JwtOptions ValidOptions() => new()
        {
            Issuer = Issuer,
            Audience = Audience,
            SigningKey = FakeKey
        };

        private static JwtAccessTokenIssuer CreateIssuer(JwtOptions? options = null) =>
            new(options ?? ValidOptions(), new FixedTimeProvider(FixedNow));

        private static TokenValidationParameters Parameters(string key = FakeKey) => new()
        {
            ValidIssuer = Issuer,
            ValidAudience = Audience,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(key)),
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateIssuerSigningKey = true,
            // The fixed test clock is in the past; lifetime is asserted through the exp claim instead.
            ValidateLifetime = false
        };

        private static async Task<TokenValidationResult> ValidateAsync(string token, string key = FakeKey) =>
            await new JsonWebTokenHandler().ValidateTokenAsync(token, Parameters(key));

        [Fact]
        public async Task Issued_token_validates_with_same_key_issuer_and_audience()
        {
            var token = CreateIssuer().Issue(UserId.From(Guid.NewGuid()), new[] { "User" });

            var result = await ValidateAsync(token.Value);

            Assert.True(result.IsValid);
        }

        [Fact]
        public async Task Token_does_not_validate_with_a_different_key()
        {
            var token = CreateIssuer().Issue(UserId.From(Guid.NewGuid()), new[] { "User" });

            var result = await ValidateAsync(token.Value, "another-fake-signing-key-9876543210-xyz");

            Assert.False(result.IsValid);
        }

        [Fact]
        public void Sub_claim_equals_the_user_id()
        {
            var userId = Guid.NewGuid();

            var token = CreateIssuer().Issue(UserId.From(userId), new[] { "User" });

            var jwt = new JsonWebToken(token.Value);
            Assert.Equal(userId.ToString(), jwt.GetClaim("sub").Value);
        }

        [Fact]
        public void Each_role_becomes_one_role_claim()
        {
            var token = CreateIssuer().Issue(UserId.From(Guid.NewGuid()), new[] { "User", "ContentAdministrator" });

            var jwt = new JsonWebToken(token.Value);
            var roles = jwt.Claims.Where(claim => claim.Type == "role").Select(claim => claim.Value).ToList();
            Assert.Equal(new[] { "User", "ContentAdministrator" }, roles);
        }

        [Fact]
        public void Expiry_is_now_plus_fifteen_minutes_with_a_fixed_clock()
        {
            var token = CreateIssuer().Issue(UserId.From(Guid.NewGuid()), new[] { "User" });

            var expected = new DateTime(2026, 1, 1, 0, 15, 0, DateTimeKind.Utc);
            Assert.Equal(expected, token.ExpiresAtUtc);
            var jwt = new JsonWebToken(token.Value);
            Assert.Equal(expected, jwt.ValidTo);
            Assert.Equal(FixedNow.UtcDateTime, jwt.ValidFrom);
        }

        [Fact]
        public void Token_carries_only_the_allowed_claims()
        {
            var token = CreateIssuer().Issue(UserId.From(Guid.NewGuid()), new[] { "User" });

            var jwt = new JsonWebToken(token.Value);
            var allowed = new HashSet<string> { "sub", "role", "jti", "iat", "nbf", "exp", "iss", "aud" };
            Assert.All(jwt.Claims, claim => Assert.Contains(claim.Type, allowed));
            Assert.False(string.IsNullOrEmpty(jwt.GetClaim("jti").Value));
        }

        [Fact]
        public void Short_signing_key_throws_invalid_operation()
        {
            var options = ValidOptions();
            options.SigningKey = "too-short";

            var exception = Assert.Throws<InvalidOperationException>(() => CreateIssuer(options));

            Assert.Equal("JWT options are invalid: SigningKey.", exception.Message);
        }

        [Fact]
        public void Blank_issuer_throws_invalid_operation()
        {
            var options = ValidOptions();
            options.Issuer = "  ";

            var exception = Assert.Throws<InvalidOperationException>(() => options.Validate());

            Assert.Equal("JWT options are invalid: Issuer.", exception.Message);
        }

        [Fact]
        public void Blank_audience_throws_invalid_operation()
        {
            var options = ValidOptions();
            options.Audience = "";

            var exception = Assert.Throws<InvalidOperationException>(() => options.Validate());

            Assert.Equal("JWT options are invalid: Audience.", exception.Message);
        }

        [Fact]
        public void Non_positive_lifetime_throws_invalid_operation()
        {
            var options = ValidOptions();
            options.AccessTokenLifetime = TimeSpan.Zero;

            var exception = Assert.Throws<InvalidOperationException>(() => options.Validate());

            Assert.Equal("JWT options are invalid: AccessTokenLifetime.", exception.Message);
        }
    }
}
