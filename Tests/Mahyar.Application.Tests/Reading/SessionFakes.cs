using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Mahyar.Application.Reading;
using Mahyar.Domain.Reading;
using Mahyar.Domain.SharedKernel;

namespace Mahyar.Application.Tests.Reading
{
    /// <summary>In-memory IReadingSessionRepository. Add and GetById are logged to a shared call list; Seed does not log.</summary>
    public sealed class FakeReadingSessionRepository : IReadingSessionRepository
    {
        private readonly List<string> _calls;
        private readonly Dictionary<ReadingSessionId, ReadingSession> _stored = new();

        public FakeReadingSessionRepository(List<string> calls)
        {
            _calls = calls;
        }

        /// <summary>Sessions passed to Add, in order.</summary>
        public List<ReadingSession> Added { get; } = new();

        /// <summary>Stores a session without logging a call (test setup only).</summary>
        public void Seed(ReadingSession session)
        {
            _stored[session.Id] = session;
        }

        public Task<ReadingSession?> GetByIdAsync(ReadingSessionId id, CancellationToken cancellationToken)
        {
            _calls.Add("GetSessionById");
            _stored.TryGetValue(id, out var session);
            return Task.FromResult<ReadingSession?>(session);
        }

        public void Add(ReadingSession session)
        {
            _calls.Add("AddSession");
            Added.Add(session);
            _stored[session.Id] = session;
        }
    }

    /// <summary>In-memory IReadingProgressQueries. Returns Result as set, and records the arguments it was called with.</summary>
    public sealed class FakeReadingProgressQueries : IReadingProgressQueries
    {
        /// <summary>The read model returned by GetAsync. Null simulates a plan that is not found for this user.</summary>
        public ReadingProgressDto? Result { get; set; }

        public UserId? LastUserId { get; private set; }

        public ReadingPlanId? LastPlanId { get; private set; }

        public Task<ReadingProgressDto?> GetAsync(UserId userId, ReadingPlanId? planId, CancellationToken cancellationToken)
        {
            LastUserId = userId;
            LastPlanId = planId;
            return Task.FromResult(Result);
        }
    }
}
