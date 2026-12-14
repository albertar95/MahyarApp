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

        /// <summary>Thrown by the next save only.</summary>
        public Exception? NextSaveException { get; set; }

        /// <summary>Lets a test put its fakes in the state the database would have after the changes are discarded.</summary>
        public Action? OnDiscard { get; set; }

        public void DiscardChanges()
        {
            _calls.Add("DiscardChanges");
            OnDiscard?.Invoke();
        }

        public Task SaveChangesAsync(CancellationToken cancellationToken)
        {
            if (NextSaveException is { } next)
            {
                NextSaveException = null;
                _calls.Add("SaveChanges");
                return Task.FromException(next);
            }

            _calls.Add("SaveChanges");
            return ThrowOnSave ? Task.FromException(SaveException) : Task.CompletedTask;
        }
    }
}
