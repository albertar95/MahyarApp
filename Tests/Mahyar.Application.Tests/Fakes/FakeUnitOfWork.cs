using Mahyar.Application.Common;

namespace Mahyar.Application.Tests.Fakes
{
    /// <summary>In-memory IUnitOfWork. SaveChangesAsync fails with SaveException when ThrowOnSave is on.</summary>
    public sealed class FakeUnitOfWork : IUnitOfWork
    {
        private readonly List<string> _calls;

        public FakeUnitOfWork(List<string> calls)
        {
            _calls = calls;
        }

        public bool ThrowOnSave { get; set; }

        /// <summary>The exception returned as a faulted task when ThrowOnSave is on.</summary>
        public Exception SaveException { get; } = new InvalidOperationException("The changes could not be saved.");

        public Task SaveChangesAsync(CancellationToken cancellationToken)
        {
            _calls.Add("SaveChanges");
            return ThrowOnSave ? Task.FromException(SaveException) : Task.CompletedTask;
        }
    }
}
