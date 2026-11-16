using System.Threading;
using System.Threading.Tasks;
using Mahyar.Domain.Common;

namespace Mahyar.Application.Common
{
    /// <summary>Reacts to one kind of domain event.</summary>
    public interface IDomainEventHandler<in TEvent> where TEvent : DomainEvent
    {
        Task HandleAsync(TEvent domainEvent, CancellationToken cancellationToken);
    }
}
