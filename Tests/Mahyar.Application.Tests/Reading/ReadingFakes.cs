using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Mahyar.Application.Reading;
using Mahyar.Domain.Reading;
using Mahyar.Domain.Reading.Services;
using Mahyar.Domain.SharedKernel;

namespace Mahyar.Application.Tests.Reading
{
    /// <summary>In-memory IReadingPlanRepository. Add and GetById are logged to a shared call list; Seed does not log.</summary>
    public sealed class FakeReadingPlanRepository : IReadingPlanRepository
    {
        private readonly List<string> _calls;
        private readonly Dictionary<ReadingPlanId, ReadingPlan> _stored = new();

        public FakeReadingPlanRepository(List<string> calls)
        {
            _calls = calls;
        }

        /// <summary>Plans passed to Add, in order.</summary>
        public List<ReadingPlan> Added { get; } = new();

        /// <summary>Stores a plan without logging a call (test setup only).</summary>
        public void Seed(ReadingPlan plan)
        {
            _stored[plan.Id] = plan;
        }

        public Task<ReadingPlan?> GetByIdAsync(ReadingPlanId id, CancellationToken cancellationToken)
        {
            _calls.Add("GetById");
            _stored.TryGetValue(id, out var plan);
            return Task.FromResult<ReadingPlan?>(plan);
        }

        public void Add(ReadingPlan plan)
        {
            _calls.Add("Add");
            Added.Add(plan);
            _stored[plan.Id] = plan;
        }
    }

    /// <summary>Verse counts for the fake Quran: Surah 1 has 7 verses, Surah 2 has 286. Other surahs are not supported.</summary>
    public sealed class FakeQuranStructure : IQuranStructure
    {
        private static readonly Dictionary<int, int> VerseCounts = new()
        {
            [1] = 7,
            [2] = 286,
        };

        public int VerseCount(SurahNumber surah)
        {
            if (VerseCounts.TryGetValue(surah.Value, out var count))
                return count;

            throw new NotSupportedException("The fake Quran structure only knows Surah 1 and Surah 2.");
        }
    }

    /// <summary>A TimeProvider that always returns the same instant.</summary>
    public sealed class ReadingFixedTimeProvider : TimeProvider
    {
        private readonly DateTimeOffset _now;

        public ReadingFixedTimeProvider(DateTimeOffset now)
        {
            _now = now;
        }

        public override DateTimeOffset GetUtcNow() => _now;
    }
}
