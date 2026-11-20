using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Mahyar.Domain.SharedKernel;

namespace Mahyar.Application.Identity
{
    /// <summary>
    /// Port for the external identity account (ADR-002). Implemented in Mahyar.Infrastructure.
    /// </summary>
    public interface IAccountGateway
    {
        Task<AccountCreationResult> CreateDisabledAccountAsync(
            UserId userId,
            Email email,
            string password,
            CancellationToken cancellationToken);

        Task EnableAccountAsync(UserId userId, CancellationToken cancellationToken);

        Task DeleteAccountAsync(UserId userId, CancellationToken cancellationToken);

        /// <summary>
        /// Lists abandoned registrations (ADR-002 point 3): accounts that are not enabled, were never enabled
        /// and were created before <paramref name="createdBeforeUtc"/>, oldest first, at most <paramref name="maxCount"/>.
        /// Returns an empty list when <paramref name="maxCount"/> is less than 1. Read only.
        /// </summary>
        Task<IReadOnlyList<UserId>> ListAbandonedRegistrationsAsync(DateTime createdBeforeUtc, int maxCount, CancellationToken cancellationToken);
    }
}
