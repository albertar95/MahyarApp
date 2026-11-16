using Mahyar.Application.Common;
using Mahyar.Domain.Common;

namespace Mahyar.Persistence.Tests.Fakes
{
    /// <summary>In-memory IDomainEventDispatcher. Records every dispatched event; throws DispatchException when ThrowOnDispatch is on.</summary>
    public sealed class FakeDomainEventDispatcher : IDomainEventDispatcher
    {
        public bool ThrowOnDispatch { get; set; }

        public Exception DispatchException { get; } = new InvalidOperationException("The event handler failed.");

        public List<DomainEvent> Dispatched { get; } = new List<DomainEvent>();

        public Task DispatchAsync(IReadOnlyCollection<DomainEvent> domainEvents, CancellationToken cancellationToken)
        {
            if (ThrowOnDispatch)
                return Task.FromException(DispatchException);

            Dispatched.AddRange(domainEvents);
            return Task.CompletedTask;
        }
    }
}
