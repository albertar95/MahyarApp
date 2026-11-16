using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Mahyar.Application.Identity.Tokens;
using Mahyar.Domain.SharedKernel;

namespace Mahyar.Application.Tests.Identity.Tokens
{
    public class LogoutHandlerTests
    {
        [Fact]
        public async Task Logout_revokes_all_tokens_of_the_command_user_exactly_once()
        {
            var refreshTokens = new FakeRefreshTokenService();
            var handler = new LogoutHandler(refreshTokens);
            var userId = new Guid("22222222-2222-2222-2222-222222222222");

            var result = await handler.HandleAsync(new LogoutCommand(userId), CancellationToken.None);

            Assert.NotNull(result);
            Assert.Equal(new[] { "RevokeAll" }, refreshTokens.Calls);
            Assert.Equal(UserId.From(userId), Assert.Single(refreshTokens.RevokedFor));
        }
    }
}
