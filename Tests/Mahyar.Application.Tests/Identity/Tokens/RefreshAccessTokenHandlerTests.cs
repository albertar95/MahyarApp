using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Mahyar.Application.Common;
using Mahyar.Application.Identity.Tokens;
using Mahyar.Application.Tests.Identity;
using Mahyar.Domain.SharedKernel;

namespace Mahyar.Application.Tests.Identity.Tokens
{
    public class RefreshAccessTokenHandlerTests
    {
        private const string ExpectedCode = "identity.invalid_refresh_token";
        private static readonly DateTime RefreshExpiry = new DateTime(2026, 1, 31, 0, 0, 0, DateTimeKind.Utc);
        private static readonly string[] RotationRoles = { "User", "ContentAdministrator" };

        private readonly List<string> _calls = new List<string>();
        private readonly FakeRefreshTokenService _refreshTokens = new FakeRefreshTokenService();
        private readonly Uc04Fakes _fakes;
        private readonly RefreshAccessTokenHandler _handler;

        public RefreshAccessTokenHandlerTests()
        {
            _fakes = new Uc04Fakes(_calls);
            _fakes.Stored.Add(Uc04Fakes.CreateUser(Uc04Fakes.KnownUserId));
            _refreshTokens.Rotation = RefreshTokenRotation.Success(
                Uc04Fakes.KnownUserId,
                RotationRoles,
                new IssuedRefreshToken("rotated-value", RefreshExpiry));
            _handler = new RefreshAccessTokenHandler(_refreshTokens, _fakes, _fakes);
        }

        private static RefreshAccessTokenCommand ValidCommand() => new("presented-value");

        private static async Task AssertInvalidRefreshToken(Func<Task> act)
        {
            var ex = await Assert.ThrowsAsync<AuthenticationFailedException>(act);

            Assert.Equal(ExpectedCode, ex.Code);
        }

        [Theory]
        [InlineData("")]
        [InlineData("   ")]
        public async Task Empty_refresh_token_throws_invalid_refresh_token_and_calls_no_port(string token)
        {
            await AssertInvalidRefreshToken(() => _handler.HandleAsync(new RefreshAccessTokenCommand(token), CancellationToken.None));

            Assert.Empty(_refreshTokens.Calls);
            Assert.Empty(_calls);
        }

        [Theory]
        [InlineData(RefreshTokenFailure.Invalid)]
        [InlineData(RefreshTokenFailure.Expired)]
        [InlineData(RefreshTokenFailure.AccountUnavailable)]
        public async Task Rotation_failure_throws_invalid_refresh_token_and_issues_no_token(RefreshTokenFailure failure)
        {
            _refreshTokens.Rotation = RefreshTokenRotation.Failed(failure);

            await AssertInvalidRefreshToken(() => _handler.HandleAsync(ValidCommand(), CancellationToken.None));

            Assert.Null(_fakes.IssuedFor);
        }

        [Fact]
        public async Task Rotation_failure_ReuseDetected_throws_invalid_refresh_token()
        {
            _refreshTokens.Rotation = RefreshTokenRotation.Failed(RefreshTokenFailure.ReuseDetected);

            await AssertInvalidRefreshToken(() => _handler.HandleAsync(ValidCommand(), CancellationToken.None));

            Assert.Null(_fakes.IssuedFor);
        }

        [Fact]
        public async Task Presented_token_is_passed_to_RotateAsync()
        {
            await _handler.HandleAsync(ValidCommand(), CancellationToken.None);

            Assert.Equal("presented-value", _refreshTokens.LastRotatedToken);
        }

        [Fact]
        public async Task Rotation_success_issues_an_access_token_for_the_user_with_the_rotation_roles()
        {
            await _handler.HandleAsync(ValidCommand(), CancellationToken.None);

            Assert.Equal<UserId?>(Uc04Fakes.KnownUserId, _fakes.IssuedFor);
            Assert.Equal(RotationRoles, _fakes.IssuedRoles);
        }

        [Fact]
        public async Task Rotation_success_returns_the_access_token_the_rotated_refresh_token_and_the_Bearer_type()
        {
            var result = await _handler.HandleAsync(ValidCommand(), CancellationToken.None);

            Assert.Equal("token-value", result.AccessToken);
            Assert.Equal(new DateTime(2026, 1, 1, 0, 15, 0, DateTimeKind.Utc), result.ExpiresAtUtc);
            Assert.Equal("Bearer", result.TokenType);
            Assert.Equal("rotated-value", result.RefreshToken);
            Assert.Equal(RefreshExpiry, result.RefreshTokenExpiresAtUtc);
        }

        [Fact]
        public async Task Rotation_success_without_a_domain_user_revokes_all_tokens_of_that_user_then_throws()
        {
            _fakes.Stored.Clear();

            await AssertInvalidRefreshToken(() => _handler.HandleAsync(ValidCommand(), CancellationToken.None));

            Assert.Equal(new[] { "Rotate", "RevokeAll" }, _refreshTokens.Calls);
            Assert.Equal(Uc04Fakes.KnownUserId, Assert.Single(_refreshTokens.RevokedFor));
            Assert.Null(_fakes.IssuedFor);
        }
    }
}
