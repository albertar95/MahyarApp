using System.Linq.Expressions;
using Mahyar.Application.Identity.Tokens;
using Mahyar.Domain.SharedKernel;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Mahyar.Infrastructure.Identity.RefreshTokens
{
    /// <summary>
    /// <see cref="IRefreshTokenService"/> with hashed, rotating tokens in the auth schema (ADR-002 points 5 and 7).
    /// A consumed token presented again revokes its whole family. Raw tokens are returned once and never stored or logged.
    /// </summary>
    public sealed class RefreshTokenService : IRefreshTokenService
    {
        private const int RevokeAttempts = 3;
        private const string ImplicitRole = "User";

        private readonly MahyarIdentityDbContext _db;
        private readonly UserManager<MahyarAccount> _userManager;
        private readonly RefreshTokenOptions _options;
        private readonly TimeProvider _timeProvider;

        public RefreshTokenService(
            MahyarIdentityDbContext db,
            UserManager<MahyarAccount> userManager,
            RefreshTokenOptions options,
            TimeProvider timeProvider)
        {
            _db = db;
            _userManager = userManager;
            _options = options;
            _timeProvider = timeProvider;
        }

        public async Task<IssuedRefreshToken> IssueAsync(UserId userId, CancellationToken cancellationToken)
        {
            var domainUserId = userId.Value;
            var account = await _db.Users
                .AsNoTracking()
                .FirstOrDefaultAsync(a => a.DomainUserId == domainUserId, cancellationToken);
            if (account is null)
            {
                throw new InvalidOperationException("No identity account exists for the user.");
            }

            var now = Now();
            var raw = RefreshTokenHasher.NewToken();
            var expires = now.Add(_options.SlidingLifetime);

            _db.RefreshTokens.Add(new RefreshTokenRecord
            {
                Id = Guid.NewGuid(),
                AccountId = account.Id,
                FamilyId = Guid.NewGuid(),
                TokenHash = RefreshTokenHasher.Hash(raw),
                CreatedAtUtc = now,
                ExpiresAtUtc = expires,
                FamilyExpiresAtUtc = now.Add(_options.AbsoluteLifetime),
                ConcurrencyStamp = Guid.NewGuid()
            });
            await _db.SaveChangesAsync(cancellationToken);

            return new IssuedRefreshToken(raw, expires);
        }

        public async Task<RefreshTokenRotation> RotateAsync(string refreshToken, CancellationToken cancellationToken)
        {
            if (string.IsNullOrWhiteSpace(refreshToken))
            {
                return RefreshTokenRotation.Failed(RefreshTokenFailure.Invalid);
            }

            var now = Now();
            var hash = RefreshTokenHasher.Hash(refreshToken);
            var record = await _db.RefreshTokens.FirstOrDefaultAsync(t => t.TokenHash == hash, cancellationToken);

            if (record is null || record.RevokedAtUtc is not null)
            {
                return RefreshTokenRotation.Failed(RefreshTokenFailure.Invalid);
            }

            // a consumed token presented again: revoke the whole family (ADR-002 point 5)
            if (record.ConsumedAtUtc is not null)
            {
                await RevokeFamilyAsync(record.FamilyId, now, cancellationToken);
                return RefreshTokenRotation.Failed(RefreshTokenFailure.ReuseDetected);
            }

            if (now >= record.ExpiresAtUtc || now >= record.FamilyExpiresAtUtc)
            {
                return RefreshTokenRotation.Failed(RefreshTokenFailure.Expired);
            }

            var account = await _userManager.FindByIdAsync(record.AccountId.ToString());
            if (account is null || !account.IsEnabled)
            {
                await RevokeFamilyAsync(record.FamilyId, now, cancellationToken);
                return RefreshTokenRotation.Failed(RefreshTokenFailure.AccountUnavailable);
            }

            // a lockout is temporary and can be caused by anyone sending wrong passwords: refuse, but keep the sessions
            if (await _userManager.IsLockedOutAsync(account))
            {
                return RefreshTokenRotation.Failed(RefreshTokenFailure.AccountUnavailable);
            }

            // same roles as at login: the implicit role "User" first, then the stored roles without duplicates (D43)
            var storedRoles = await _userManager.GetRolesAsync(account);
            var roles = new List<string> { ImplicitRole };
            foreach (var role in storedRoles)
            {
                if (!roles.Contains(role, StringComparer.Ordinal))
                {
                    roles.Add(role);
                }
            }

            // sliding expiry, never beyond the absolute limit of the family (ADR-002 point 7)
            var slidingExpiry = now.Add(_options.SlidingLifetime);
            var familyExpiry = AsUtc(record.FamilyExpiresAtUtc);
            var newExpiry = slidingExpiry < familyExpiry ? slidingExpiry : familyExpiry;

            var raw = RefreshTokenHasher.NewToken();
            record.ConsumedAtUtc = now;
            record.ConcurrencyStamp = Guid.NewGuid();
            _db.RefreshTokens.Add(new RefreshTokenRecord
            {
                Id = Guid.NewGuid(),
                AccountId = record.AccountId,
                FamilyId = record.FamilyId,
                TokenHash = RefreshTokenHasher.Hash(raw),
                CreatedAtUtc = now,
                ExpiresAtUtc = newExpiry,
                FamilyExpiresAtUtc = record.FamilyExpiresAtUtc,
                ConcurrencyStamp = Guid.NewGuid()
            });

            try
            {
                await _db.SaveChangesAsync(cancellationToken);
            }
            catch (DbUpdateConcurrencyException)
            {
                // two rotations of the same token at once: treat the loser as reuse
                var familyId = record.FamilyId;
                _db.ChangeTracker.Clear();
                await RevokeFamilyAsync(familyId, now, cancellationToken);
                return RefreshTokenRotation.Failed(RefreshTokenFailure.ReuseDetected);
            }

            return RefreshTokenRotation.Success(
                UserId.From(account.DomainUserId),
                roles.ToArray(),
                new IssuedRefreshToken(raw, newExpiry));
        }

        public async Task RevokeAllAsync(UserId userId, CancellationToken cancellationToken)
        {
            var domainUserId = userId.Value;
            var accountId = await _db.Users
                .AsNoTracking()
                .Where(a => a.DomainUserId == domainUserId)
                .Select(a => (Guid?)a.Id)
                .FirstOrDefaultAsync(cancellationToken);
            if (accountId is not { } id)
            {
                return;
            }

            await RevokeAsync(t => t.AccountId == id && t.RevokedAtUtc == null, Now(), cancellationToken);
        }

        private Task RevokeFamilyAsync(Guid familyId, DateTime now, CancellationToken cancellationToken) =>
            RevokeAsync(t => t.FamilyId == familyId && t.RevokedAtUtc == null, now, cancellationToken);

        private async Task RevokeAsync(
            Expression<Func<RefreshTokenRecord, bool>> notRevoked,
            DateTime now,
            CancellationToken cancellationToken)
        {
            for (var attempt = 1; ; attempt++)
            {
                var tokens = await _db.RefreshTokens.Where(notRevoked).ToListAsync(cancellationToken);
                foreach (var token in tokens)
                {
                    token.RevokedAtUtc = now;
                    token.ConcurrencyStamp = Guid.NewGuid();
                }

                try
                {
                    await _db.SaveChangesAsync(cancellationToken);
                    return;
                }
                catch (DbUpdateConcurrencyException) when (attempt < RevokeAttempts)
                {
                    // another request changed a token meanwhile: reload and try again
                    _db.ChangeTracker.Clear();
                }
            }
        }

        private DateTime Now() => _timeProvider.GetUtcNow().UtcDateTime;

        private static DateTime AsUtc(DateTime value) => DateTime.SpecifyKind(value, DateTimeKind.Utc);
    }
}
