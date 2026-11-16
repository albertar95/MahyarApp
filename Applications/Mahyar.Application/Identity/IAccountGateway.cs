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
    }
}
