using System;
using Mahyar.Application.Common;
using Mahyar.Application.Identity;
using Mahyar.Application.Identity.Tokens;
using Mahyar.Application.Identity.Uc04Login;
using Mahyar.Application.Tests.Identity.Tokens;
using Mahyar.Domain.SharedKernel;

namespace Mahyar.Application.Tests.Identity
{
    public class Uc04LoginHandlerTests
    {
        private const string ExpectedMessage = "The email or password is incorrect.";
        private const string ExpectedCode = "identity.invalid_credentials";

        private readonly List<string> _calls = new List<string>();
        private readonly Uc04Fakes _fakes;
        private readonly FakeRefreshTokenService _refreshTokens = new FakeRefreshTokenService();
        private readonly Uc04LoginHandler _handler;

        public Uc04LoginHandlerTests()
        {
            _fakes = new Uc04Fakes(_calls);
            _fakes.Stored.Add(Uc04Fakes.CreateUser(Uc04Fakes.KnownUserId));
            _handler = new Uc04LoginHandler(_fakes, _fakes, _fakes, _refreshTokens);
        }

        private static Uc04LoginCommand ValidCommand() => new("ali@example.com", "P@ssw0rd!");

        private static async Task AssertInvalidCredentials(Func<Task> act)
        {
            var ex = await Assert.ThrowsAsync<AuthenticationFailedException>(act);

            Assert.Equal(ExpectedCode, ex.Code);
            Assert.Equal(ExpectedMessage, ex.Message);
        }

        [Fact]
        public async Task Login_success_returns_the_token_its_expiry_and_the_Bearer_type()
        {
            var result = await _handler.HandleAsync(ValidCommand(), CancellationToken.None);

            Assert.Equal("token-value", result.AccessToken);
            Assert.Equal(new DateTime(2026, 1, 1, 0, 15, 0, DateTimeKind.Utc), result.ExpiresAtUtc);
            Assert.Equal("Bearer", result.TokenType);
        }

        [Fact]
        public async Task Login_success_returns_the_refresh_token_and_its_expiry_issued_for_the_logged_in_user()
        {
            var expiry = new DateTime(2026, 1, 31, 0, 0, 0, DateTimeKind.Utc);
            _refreshTokens.Issued = new IssuedRefreshToken("refresh-value", expiry);

            var result = await _handler.HandleAsync(ValidCommand(), CancellationToken.None);

            Assert.Equal("refresh-value", result.RefreshToken);
            Assert.Equal(expiry, result.RefreshTokenExpiresAtUtc);
            Assert.Equal<UserId?>(Uc04Fakes.KnownUserId, _refreshTokens.IssuedFor);
        }

        [Fact]
        public async Task Login_failure_does_not_call_IssueAsync()
        {
            _fakes.GatewayResult = AuthenticationResult.Failed(AuthenticationFailure.InvalidCredentials);

            await AssertInvalidCredentials(() => _handler.HandleAsync(ValidCommand(), CancellationToken.None));

            Assert.Empty(_refreshTokens.Calls);
        }

        [Fact]
        public async Task Login_success_passes_the_user_id_and_the_roles_to_the_issuer()
        {
            _fakes.GatewayResult = AuthenticationResult.Success(Uc04Fakes.KnownUserId, new[] { "User", "ContentAdministrator" });

            await _handler.HandleAsync(ValidCommand(), CancellationToken.None);

            Assert.Equal<UserId?>(Uc04Fakes.KnownUserId, _fakes.IssuedFor);
            Assert.Equal(new[] { "User", "ContentAdministrator" }, _fakes.IssuedRoles);
        }

        [Fact]
        public async Task Login_success_calls_the_gateway_then_the_user_lookup_then_the_issuer()
        {
            await _handler.HandleAsync(ValidCommand(), CancellationToken.None);

            Assert.Equal(new[] { "Authenticate", "GetById", "Issue" }, _calls);
        }

        [Fact]
        public async Task Login_passes_the_normalised_email_and_the_password_to_the_gateway()
        {
            await _handler.HandleAsync(ValidCommand() with { Email = "  Ali@Example.COM " }, CancellationToken.None);

            Assert.Equal("ali@example.com", _fakes.LastEmail?.Value);
            Assert.Equal("P@ssw0rd!", _fakes.LastPassword);
        }

        [Theory]
        [InlineData(AuthenticationFailure.InvalidCredentials)]
        [InlineData(AuthenticationFailure.LockedOut)]
        [InlineData(AuthenticationFailure.NotEnabled)]
        public async Task Login_gateway_failure_throws_the_same_invalid_credentials_error_and_issues_no_token(AuthenticationFailure failure)
        {
            _fakes.GatewayResult = AuthenticationResult.Failed(failure);

            await AssertInvalidCredentials(() => _handler.HandleAsync(ValidCommand(), CancellationToken.None));

            Assert.Equal(new[] { "Authenticate" }, _calls);
            Assert.Null(_fakes.IssuedFor);
        }

        [Fact]
        public async Task Login_without_a_domain_user_throws_the_same_invalid_credentials_error_and_issues_no_token()
        {
            _fakes.Stored.Clear();

            await AssertInvalidCredentials(() => _handler.HandleAsync(ValidCommand(), CancellationToken.None));

            Assert.Equal(new[] { "Authenticate", "GetById" }, _calls);
            Assert.Null(_fakes.IssuedFor);
        }

        [Theory]
        [InlineData("not-an-email")]
        [InlineData("")]
        public async Task Login_malformed_email_throws_the_same_invalid_credentials_error_and_calls_no_port(string email)
        {
            await AssertInvalidCredentials(() => _handler.HandleAsync(ValidCommand() with { Email = email }, CancellationToken.None));

            Assert.Empty(_calls);
        }

        [Fact]
        public async Task Login_failure_message_does_not_contain_the_password()
        {
            _fakes.GatewayResult = AuthenticationResult.Failed(AuthenticationFailure.InvalidCredentials);

            var ex = await Assert.ThrowsAsync<AuthenticationFailedException>(
                () => _handler.HandleAsync(ValidCommand(), CancellationToken.None));

            Assert.DoesNotContain("P@ssw0rd!", ex.Message);
        }
    }
}
