using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Mahyar.Domain.Common;

namespace Mahyar.Application.Common
{
    /// <summary>Sends domain events to their handlers.</summary>
    public interface IDomainEventDispatcher
    {
        Task DispatchAsync(IReadOnlyCollection<DomainEvent> domainEvents, CancellationToken cancellationToken);
    }
}
