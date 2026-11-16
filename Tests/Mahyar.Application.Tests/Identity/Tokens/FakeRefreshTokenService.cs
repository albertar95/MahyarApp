using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Mahyar.Application.Identity.Tokens;
using Mahyar.Domain.SharedKernel;

namespace Mahyar.Application.Tests.Identity.Tokens
{
    /// <summary>
    /// In-memory IRefreshTokenService. RotateAsync returns <see cref="Rotation"/> and IssueAsync returns <see cref="Issued"/>.
    /// Every call is recorded in <see cref="Calls"/>, and the arguments of the last call are kept for assertions.
    /// </summary>
    public sealed class FakeRefreshTokenService : IRefreshTokenService
    {
        /// <summary>Result returned by RotateAsync. Defaults to a refusal with <see cref="RefreshTokenFailure.Invalid"/>.</summary>
        public RefreshTokenRotation Rotation { get; set; } = RefreshTokenRotation.Failed(RefreshTokenFailure.Invalid);

        /// <summary>Token returned by IssueAsync.</summary>
        public IssuedRefreshToken Issued { get; set; } = new("refresh-value", new DateTime(2026, 1, 31, 0, 0, 0, DateTimeKind.Utc));

        /// <summary>The names of the port methods called, in order: Issue, Rotate, RevokeAll.</summary>
        public List<string> Calls { get; } = new List<string>();

        /// <summary>The token the last RotateAsync call received.</summary>
        public string? LastRotatedToken { get; private set; }

        /// <summary>The user the last IssueAsync call received.</summary>
        public UserId? IssuedFor { get; private set; }

        /// <summary>Every user passed to RevokeAllAsync, in order.</summary>
        public List<UserId> RevokedFor { get; } = new List<UserId>();

        public Task<IssuedRefreshToken> IssueAsync(UserId userId, CancellationToken cancellationToken)
        {
            Calls.Add("Issue");
            IssuedFor = userId;
            return Task.FromResult(Issued);
        }

        public Task<RefreshTokenRotation> RotateAsync(string refreshToken, CancellationToken cancellationToken)
        {
            Calls.Add("Rotate");
            LastRotatedToken = refreshToken;
            return Task.FromResult(Rotation);
        }

        public Task RevokeAllAsync(UserId userId, CancellationToken cancellationToken)
        {
            Calls.Add("RevokeAll");
            RevokedFor.Add(userId);
            return Task.CompletedTask;
        }
    }
}
