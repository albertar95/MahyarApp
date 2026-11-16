using Mahyar.Application.QuranContent;
using Mahyar.Domain.QuranContent;
using Mahyar.Domain.SharedKernel;

namespace Mahyar.Application.Tests.QuranContent
{
    /// <summary>In-memory ISurahRepository with a preset of existing surah numbers.</summary>
    public sealed class FakeSurahRepository : ISurahRepository
    {
        private readonly HashSet<int> _existing;

        public FakeSurahRepository(IEnumerable<int>? existing = null)
        {
            _existing = new HashSet<int>(existing ?? Array.Empty<int>());
        }

        public List<Surah> Added { get; } = new List<Surah>();

        public Task<bool> ExistsAsync(SurahNumber number, CancellationToken cancellationToken)
        {
            return Task.FromResult(_existing.Contains(number.Value));
        }

        public void Add(Surah surah)
        {
            Added.Add(surah);
        }
    }

    /// <summary>In-memory IQuranImportLog.</summary>
    public sealed class FakeQuranImportLog : IQuranImportLog
    {
        public List<QuranImportRecord> Added { get; } = new List<QuranImportRecord>();

        public void Add(QuranImportRecord record)
        {
            Added.Add(record);
        }
    }

    /// <summary>TimeProvider that always returns the same UTC instant.</summary>
    public sealed class FixedTimeProvider : TimeProvider
    {
        private readonly DateTimeOffset _now;

        public FixedTimeProvider(DateTimeOffset now)
        {
            _now = now;
        }

        public override DateTimeOffset GetUtcNow() => _now;
    }
}
