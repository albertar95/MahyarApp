namespace Mahyar.Application.Tests.Fakes
{
    /// <summary>Minimal IServiceProvider: returns the instance registered for an exact service type, otherwise null.</summary>
    public sealed class FakeServiceProvider : IServiceProvider
    {
        private readonly Dictionary<Type, object> _services = new Dictionary<Type, object>();

        /// <summary>Every service type that GetService was asked for, in order.</summary>
        public List<Type> RequestedTypes { get; } = new List<Type>();

        public FakeServiceProvider Register(Type serviceType, object instance)
        {
            _services[serviceType] = instance;
            return this;
        }

        public object? GetService(Type serviceType)
        {
            RequestedTypes.Add(serviceType);
            return _services.TryGetValue(serviceType, out var instance) ? instance : null;
        }
    }
}
