using System.Threading;
using System.Threading.Tasks;
using Mahyar.Application.Common;

namespace Mahyar.Application.Identity.Tokens
{
    /// <summary>
    /// Refresh the access token (ADR-002 points 4 and 5). Orchestration only. Every failure throws the same
    /// AuthenticationFailedException, so the response does not reveal why the token was refused (F50).
    /// </summary>
    public sealed class RefreshAccessTokenHandler : ICommandHandler<RefreshAccessTokenCommand, RefreshAccessTokenResult>
    {
        private const string FailureCode = "identity.invalid_refresh_token";
        private const string FailureMessage = "The refresh token is not valid.";

        private readonly IRefreshTokenService _refreshTokens;
        private readonly IUserRepository _users;
        private readonly IAccessTokenIssuer _tokens;

        public RefreshAccessTokenHandler(IRefreshTokenService refreshTokens, IUserRepository users, IAccessTokenIssuer tokens)
        {
            _refreshTokens = refreshTokens;
            _users = users;
            _tokens = tokens;
        }

        public async Task<RefreshAccessTokenResult> HandleAsync(RefreshAccessTokenCommand command, CancellationToken cancellationToken)
        {
            // (1) an empty token gives the same failure and no port is called (F50)
            if (string.IsNullOrWhiteSpace(command.RefreshToken))
                throw InvalidRefreshToken();

            // (2) rotate: consume the presented token and get a new one in the same family (ADR-002 point 5)
            var rotation = await _refreshTokens.RotateAsync(command.RefreshToken, cancellationToken);
            if (!rotation.Succeeded || rotation.UserId is not { } userId || rotation.NewToken is not { } newToken)
                throw InvalidRefreshToken();

            // (3) refuse when no Domain User exists for the account (ADR-002 point 4); the family is revoked
            var user = await _users.GetByIdAsync(userId, cancellationToken);
            if (user is null)
            {
                await _refreshTokens.RevokeAllAsync(userId, cancellationToken);
                throw InvalidRefreshToken();
            }

            // (4) issue the access token with the roles from the rotation
            var accessToken = _tokens.Issue(userId, rotation.Roles);

            // (5) return the new access token and the rotated refresh token
            return new RefreshAccessTokenResult(accessToken.Value, accessToken.ExpiresAtUtc, "Bearer", newToken.Token, newToken.ExpiresAtUtc);
        }

        private static AuthenticationFailedException InvalidRefreshToken() =>
            new(FailureCode, FailureMessage);
    }
}
