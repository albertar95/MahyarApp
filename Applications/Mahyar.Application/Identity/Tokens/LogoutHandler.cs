using System.Threading;
using System.Threading.Tasks;
using Mahyar.Application.Common;
using Mahyar.Domain.SharedKernel;

namespace Mahyar.Application.Identity.Tokens
{
    /// <summary>
    /// Logout (ADR-002 point 5, F48): revokes all refresh tokens of the calling user.
    /// Access tokens stay valid until they expire (15 minutes).
    /// </summary>
    public sealed class LogoutHandler : ICommandHandler<LogoutCommand, LogoutResult>
    {
        private readonly IRefreshTokenService _refreshTokens;

        public LogoutHandler(IRefreshTokenService refreshTokens)
        {
            _refreshTokens = refreshTokens;
        }

        public async Task<LogoutResult> HandleAsync(LogoutCommand command, CancellationToken cancellationToken)
        {
            await _refreshTokens.RevokeAllAsync(UserId.From(command.UserId), cancellationToken);
            return new LogoutResult();
        }
    }
}
