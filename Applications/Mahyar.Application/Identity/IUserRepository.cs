using System.Threading;
using System.Threading.Tasks;
using Mahyar.Domain.Identity;
using Mahyar.Domain.SharedKernel;

namespace Mahyar.Application.Identity
{
    /// <summary>Repository for the User aggregate. Implemented in Mahyar.Persistence (ADR-001).</summary>
    public interface IUserRepository
    {
        Task<User?> GetByIdAsync(UserId id, CancellationToken cancellationToken);

        Task<bool> ExistsByEmailAsync(Email email, CancellationToken cancellationToken);

        void Add(User user);

        /// <summary>Marks the User for removal; saving is done by the unit of work.</summary>
        void Remove(User user);
    }
}
