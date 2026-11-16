using System;
using System.Threading;
using System.Threading.Tasks;
using Mahyar.Application.Common;
using Mahyar.Application.Identity.Tokens;
using Mahyar.Domain.SharedKernel;

namespace Mahyar.Application.Identity.Uc04Login
{
    /// <summary>
    /// UC-04 Login (ADR-002 points 4 and 8). Orchestration only. Every failure throws the same
    /// AuthenticationFailedException, so the response does not reveal whether an account exists.
    /// </summary>
    public sealed class Uc04LoginHandler : ICommandHandler<Uc04LoginCommand, Uc04LoginResult>
    {
        private const string FailureCode = "identity.invalid_credentials";
        private const string FailureMessage = "The email or password is incorrect.";

        private readonly IAuthenticationGateway _authentication;
        private readonly IUserRepository _users;
        private readonly IAccessTokenIssuer _tokens;
        private readonly IRefreshTokenService _refreshTokens;

        public Uc04LoginHandler(IAuthenticationGateway authentication, IUserRepository users, IAccessTokenIssuer tokens, IRefreshTokenService refreshTokens)
        {
            _authentication = authentication;
            _users = users;
            _tokens = tokens;
            _refreshTokens = refreshTokens;
        }

        public async Task<Uc04LoginResult> HandleAsync(Uc04LoginCommand command, CancellationToken cancellationToken)
        {
            // (1) build the value object; a malformed email gives the same failure and no port is called
            Email email;
            try
            {
                email = Email.Create(command.Email);
            }
            catch (ArgumentException)
            {
                throw InvalidCredentials();
            }

            // (2) check the credentials with the identity account
            var result = await _authentication.AuthenticateAsync(email, command.Password, cancellationToken);
            if (!result.Succeeded || result.UserId is not { } userId)
                throw InvalidCredentials();

            // (3) refuse sign-in when no Domain User exists for the account (ADR-002 point 4)
            var user = await _users.GetByIdAsync(userId, cancellationToken);
            if (user is null)
                throw InvalidCredentials();

            // (4) issue the access token and a new refresh token family (ADR-002 points 4 and 5)
            var token = _tokens.Issue(userId, result.Roles);
            var refreshToken = await _refreshTokens.IssueAsync(userId, cancellationToken);

            // (5) return both tokens
            return new Uc04LoginResult(token.Value, token.ExpiresAtUtc, "Bearer", refreshToken.Token, refreshToken.ExpiresAtUtc);
        }

        private static AuthenticationFailedException InvalidCredentials() =>
            new(FailureCode, FailureMessage);
    }
}
