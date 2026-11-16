using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using Mahyar.Domain.Common;

namespace Mahyar.Application.Common
{
    /// <summary>
    /// Resolves the handlers of each domain event from the service provider and awaits them in order.
    /// An event with no registered handlers is ignored.
    /// </summary>
    public sealed class DomainEventDispatcher : IDomainEventDispatcher
    {
        private static readonly MethodInfo InvokeHandlersMethod =
            typeof(DomainEventDispatcher).GetMethod(nameof(InvokeHandlersAsync), BindingFlags.NonPublic | BindingFlags.Static)
            ?? throw new InvalidOperationException("InvokeHandlersAsync was not found.");

        private readonly IServiceProvider _serviceProvider;

        public DomainEventDispatcher(IServiceProvider serviceProvider)
        {
            ArgumentNullException.ThrowIfNull(serviceProvider);

            _serviceProvider = serviceProvider;
        }

        public async Task DispatchAsync(IReadOnlyCollection<DomainEvent> domainEvents, CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(domainEvents);

            foreach (var domainEvent in domainEvents)
            {
                var eventType = domainEvent.GetType();
                var handlersType = typeof(IEnumerable<>).MakeGenericType(typeof(IDomainEventHandler<>).MakeGenericType(eventType));
                var handlers = _serviceProvider.GetService(handlersType);

                if (handlers is null)
                    continue;

                var invoke = InvokeHandlersMethod.MakeGenericMethod(eventType);
                var arguments = new object[] { handlers, domainEvent, cancellationToken };
                var running = (Task)invoke.Invoke(null, arguments)!;

                await running;
            }
        }

        private static async Task InvokeHandlersAsync<TEvent>(
            IEnumerable<IDomainEventHandler<TEvent>> handlers,
            TEvent domainEvent,
            CancellationToken cancellationToken)
            where TEvent : DomainEvent
        {
            foreach (var handler in handlers)
                await handler.HandleAsync(domainEvent, cancellationToken);
        }
    }
}
