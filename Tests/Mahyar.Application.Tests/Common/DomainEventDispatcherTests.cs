using Mahyar.Application.Common;
using Mahyar.Application.Tests.Fakes;
using Mahyar.Domain.Common;
using Mahyar.Domain.Identity.Events;
using Mahyar.Domain.SharedKernel;

namespace Mahyar.Application.Tests.Common
{
    public class DomainEventDispatcherTests
    {
        private static readonly Type UserRegisteredHandlersType =
            typeof(IEnumerable<IDomainEventHandler<UserRegistered>>);

        private static UserRegistered NewEvent() =>
            new(UserId.New(), Email.Create("ali@example.com"), Language.Create("fa"));

        [Fact]
        public async Task Dispatch_calls_the_handlers_of_the_event_type_in_registration_order()
        {
            var log = new List<string>();
            var first = new RecordingHandler("first", log);
            var second = new RecordingHandler("second", log);
            var provider = new FakeServiceProvider()
                .Register(UserRegisteredHandlersType, new List<IDomainEventHandler<UserRegistered>> { first, second });
            var dispatcher = new DomainEventDispatcher(provider);

            await dispatcher.DispatchAsync(new DomainEvent[] { NewEvent() }, CancellationToken.None);

            Assert.Equal(new[] { "first", "second" }, log);
        }

        [Fact]
        public async Task Dispatch_passes_the_same_event_instance_to_each_handler()
        {
            var log = new List<string>();
            var handler = new RecordingHandler("only", log);
            var provider = new FakeServiceProvider()
                .Register(UserRegisteredHandlersType, new List<IDomainEventHandler<UserRegistered>> { handler });
            var dispatcher = new DomainEventDispatcher(provider);
            var evt = NewEvent();

            await dispatcher.DispatchAsync(new DomainEvent[] { evt }, CancellationToken.None);

            Assert.Same(evt, handler.Received);
        }

        [Fact]
        public async Task Dispatch_with_no_registered_handlers_is_a_no_op()
        {
            var provider = new FakeServiceProvider();
            var dispatcher = new DomainEventDispatcher(provider);

            await dispatcher.DispatchAsync(new DomainEvent[] { NewEvent() }, CancellationToken.None);

            Assert.Single(provider.RequestedTypes);
            Assert.Equal(UserRegisteredHandlersType, provider.RequestedTypes[0]);
        }

        [Fact]
        public async Task Dispatch_with_an_empty_event_list_is_a_no_op()
        {
            var log = new List<string>();
            var provider = new FakeServiceProvider()
                .Register(UserRegisteredHandlersType, new List<IDomainEventHandler<UserRegistered>> { new RecordingHandler("handler", log) });
            var dispatcher = new DomainEventDispatcher(provider);

            await dispatcher.DispatchAsync(Array.Empty<DomainEvent>(), CancellationToken.None);

            Assert.Empty(provider.RequestedTypes);
            Assert.Empty(log);
        }

        private sealed class RecordingHandler : IDomainEventHandler<UserRegistered>
        {
            private readonly string _name;
            private readonly List<string> _log;

            public RecordingHandler(string name, List<string> log)
            {
                _name = name;
                _log = log;
            }

            public UserRegistered? Received { get; private set; }

            public Task HandleAsync(UserRegistered domainEvent, CancellationToken cancellationToken)
            {
                Received = domainEvent;
                _log.Add(_name);
                return Task.CompletedTask;
            }
        }
    }
}
