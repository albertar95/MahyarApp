using System;

namespace Mahyar.Infrastructure.Tests.RefreshTokens
{
    /// <summary>A clock that stands still until the test moves it with <see cref="Advance"/>. Replaces Microsoft.Extensions.TimeProvider.Testing.</summary>
    public sealed class FakeTimeProvider : TimeProvider
    {
        private DateTimeOffset _now;

        public FakeTimeProvider(DateTimeOffset now)
        {
            _now = now;
        }

        public override DateTimeOffset GetUtcNow() => _now;

        public void Advance(TimeSpan by)
        {
            _now = _now.Add(by);
        }
    }
}
