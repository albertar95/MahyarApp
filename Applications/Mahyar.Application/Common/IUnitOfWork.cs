using System.Threading;
using System.Threading.Tasks;

namespace Mahyar.Application.Common
{
    /// <summary>
    /// Saves pending changes. Implemented in Mahyar.Persistence: it saves, then dispatches domain events.
    /// </summary>
    public interface IUnitOfWork
    {
        Task SaveChangesAsync(CancellationToken cancellationToken);

        /// <summary>Forgets every unsaved change and loaded entity, to start again after a conflict.</summary>
        void DiscardChanges();
    }
}
