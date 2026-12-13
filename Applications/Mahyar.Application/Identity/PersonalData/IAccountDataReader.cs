using Mahyar.Domain.SharedKernel;

namespace Mahyar.Application.Identity.PersonalData
{
    /// <summary>Port for the non-secret data of the identity account (UC-55). Implemented in Mahyar.Infrastructure.</summary>
    public interface IAccountDataReader
    {
        Task<AccountData?> ReadAsync(UserId userId, CancellationToken cancellationToken);
    }

    /// <summary>Never holds password hashes, tokens or other secrets.</summary>
    public sealed record AccountData(
        DateTime CreatedAtUtc,
        DateTime? EnabledAtUtc,
        IReadOnlyList<string> Roles,
        DateTimeOffset? LockoutEndUtc,
        int FailedSignInCount,
        IReadOnlyList<SignInRecord> SignIns);

    public sealed record SignInRecord(DateTime CreatedAtUtc, DateTime ExpiresAtUtc);
}
