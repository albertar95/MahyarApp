namespace Mahyar.Application.Identity.Cleanup
{
    /// <summary>
    /// Counts reported by one clean-up run (ADR-002 point 3, finding S3). It holds no emails or other personal data.
    /// </summary>
    public sealed record OrphanAccountCleanupResult(int Found, int AccountsRemoved, int UsersRemoved, bool StoppedOnError);
}
