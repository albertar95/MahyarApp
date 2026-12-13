using Mahyar.Application.Identity.PersonalData;
using Mahyar.Domain.SharedKernel;
using Microsoft.EntityFrameworkCore;

namespace Mahyar.Infrastructure.Identity
{
    /// <summary>
    /// Reads the non-secret data of an identity account for UC-55. Password hashes, security stamps and token
    /// hashes are never selected.
    /// </summary>
    public sealed class AccountDataReader : IAccountDataReader
    {
        private readonly MahyarIdentityDbContext _db;

        public AccountDataReader(MahyarIdentityDbContext db)
        {
            _db = db;
        }

        public async Task<AccountData?> ReadAsync(UserId userId, CancellationToken cancellationToken)
        {
            var domainUserId = userId.Value;
            var account = await _db.Users
                .AsNoTracking()
                .Where(a => a.DomainUserId == domainUserId)
                .Select(a => new { a.Id, a.CreatedAtUtc, a.EnabledAtUtc, a.LockoutEnd, a.AccessFailedCount })
                .FirstOrDefaultAsync(cancellationToken);
            if (account is null)
            {
                return null;
            }

            var roles = await (
                from userRole in _db.UserRoles
                join role in _db.Roles on userRole.RoleId equals role.Id
                where userRole.UserId == account.Id
                select role.Name!).ToListAsync(cancellationToken);

            var tokens = await _db.RefreshTokens
                .AsNoTracking()
                .Where(t => t.AccountId == account.Id)
                .Select(t => new { t.FamilyId, t.CreatedAtUtc, t.ExpiresAtUtc })
                .ToListAsync(cancellationToken);

            return new AccountData(
                Utc(account.CreatedAtUtc),
                account.EnabledAtUtc is { } enabled ? Utc(enabled) : null,
                roles,
                account.LockoutEnd,
                account.AccessFailedCount,
                // one token family is one sign-in; rotations inside it only extend it
                tokens.GroupBy(t => t.FamilyId)
                    .Select(family => new SignInRecord(
                        Utc(family.Min(t => t.CreatedAtUtc)), Utc(family.Max(t => t.ExpiresAtUtc))))
                    .OrderBy(signIn => signIn.CreatedAtUtc)
                    .ToList());
        }

        private static DateTime Utc(DateTime value) => DateTime.SpecifyKind(value, DateTimeKind.Utc);
    }
}
