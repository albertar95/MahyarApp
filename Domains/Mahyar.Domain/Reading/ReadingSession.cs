using System;
using Mahyar.Domain.Common;
using Mahyar.Domain.Reading.Events;
using Mahyar.Domain.SharedKernel;

namespace Mahyar.Domain.Reading
{
    public enum ReadingSessionStatus
    {
        Started = 1,
        Paused = 2,
        Completed = 3
    }

    /// <summary>
    /// UC-23/UC-24 — a single sitting of Quran reading. Modeled as its own aggregate,
    /// separate from ReadingPlan, because per Entities.txt it "has its own lifecycle:
    /// Started / Paused / Resumed / Completed" independent of any plan it might belong to.
    /// </summary>
    public sealed class ReadingSession : AggregateRoot<ReadingSessionId>
    {
        public UserId UserId { get; private set; }
        public ReadingPlanId? ReadingPlanId { get; private set; }
        public ReadingSessionStatus Status { get; private set; }
        public DateTime StartedAtUtc { get; private set; }
        public DateTime? CompletedAtUtc { get; private set; }
        public VerseReference? LastPosition { get; private set; }

        // EF Core materialisation only.
        private ReadingSession()
            : base(default)
        {
        }

        private ReadingSession(
            ReadingSessionId id,
            UserId userId,
            ReadingPlanId? readingPlanId,
            DateTime startedAtUtc)
            : base(id)
        {
            UserId = userId;
            ReadingPlanId = readingPlanId;
            StartedAtUtc = startedAtUtc;
            Status = ReadingSessionStatus.Started;
        }

        public static ReadingSession Start(
            ReadingSessionId id,
            UserId userId,
            ReadingPlanId? readingPlanId,
            DateTime startedAtUtc)
        {
            var session = new ReadingSession(id, userId, readingPlanId, startedAtUtc);

            session.RaiseDomainEvent(new ReadingSessionStarted(id, userId));

            return session;
        }

        public void Pause()
        {
            EnsureActive();

            Status = ReadingSessionStatus.Paused;

            RaiseDomainEvent(new ReadingSessionPaused(Id));
        }

        public void Resume()
        {
            if (Status != ReadingSessionStatus.Paused)
                throw new InvalidOperationException("Only a paused session can be resumed.");

            Status = ReadingSessionStatus.Started;

            RaiseDomainEvent(new ReadingSessionResumed(Id));
        }

        /// <summary>
        /// UC-24 — Complete Reading Session. "A completed session cannot be completed
        /// again" is enforced here as an aggregate invariant.
        /// </summary>
        public void Complete(VerseReference lastPosition, DateTime completedAtUtc)
        {
            if (Status == ReadingSessionStatus.Completed)
                throw new InvalidOperationException("This reading session has already been completed.");

            // UC-24: completion cannot precede the start.
            if (completedAtUtc < StartedAtUtc)
                throw new ArgumentException("A session cannot complete before it started.", nameof(completedAtUtc));

            Status = ReadingSessionStatus.Completed;
            LastPosition = lastPosition;
            CompletedAtUtc = completedAtUtc;

            RaiseDomainEvent(new ReadingSessionCompleted(Id, UserId, ReadingPlanId, lastPosition));
        }

        public ReadingDuration? Duration =>
            CompletedAtUtc is null
                ? null
                : ReadingDuration.Create(CompletedAtUtc.Value - StartedAtUtc);

        private void EnsureActive()
        {
            if (Status != ReadingSessionStatus.Started)
                throw new InvalidOperationException("Only an active session can be paused.");
        }
    }
}
