using System;
using Mahyar.Domain.Reading;
using Mahyar.Domain.Reading.Events;
using Mahyar.Domain.SharedKernel;
using Xunit;

namespace Mahyar.Domain.Tests.Reading
{
    public class ReadingSessionTests
    {
        private static readonly DateTime StartedAt = new(2026, 1, 1, 10, 0, 0, DateTimeKind.Utc);

        private static ReadingSession NewSession() =>
            ReadingSession.Start(ReadingSessionId.New(), UserId.New(), null, StartedAt);

        [Fact]
        public void Start_RaisesReadingSessionStarted()
        {
            var sessionId = ReadingSessionId.New();
            var userId = UserId.New();

            var session = ReadingSession.Start(sessionId, userId, null, StartedAt);

            var evt = Assert.IsType<ReadingSessionStarted>(Assert.Single(session.DomainEvents));
            Assert.Equal(sessionId, evt.ReadingSessionId);
            Assert.Equal(userId, evt.UserId);
            Assert.Equal(ReadingSessionStatus.Started, session.Status);
        }

        [Fact]
        public void PauseThenResume_RaisesReadingSessionPausedAndResumed()
        {
            var session = NewSession();

            session.Pause();
            session.Resume();

            Assert.Equal(ReadingSessionStatus.Started, session.Status);
            Assert.Collection(
                session.DomainEvents,
                e => Assert.IsType<ReadingSessionStarted>(e),
                e => Assert.IsType<ReadingSessionPaused>(e),
                e => Assert.IsType<ReadingSessionResumed>(e));
        }

        [Fact]
        public void Resume_WhenStarted_Throws()
        {
            var session = NewSession();

            var ex = Assert.Throws<InvalidOperationException>(() => session.Resume());

            Assert.Equal("Only a paused session can be resumed.", ex.Message);
        }

        [Fact]
        public void Complete_FromPaused_Succeeds()
        {
            var session = NewSession();
            session.Pause();
            var completedAt = StartedAt.AddMinutes(30);

            session.Complete(VerseReference.Create(1, 7), completedAt);

            Assert.Equal(ReadingSessionStatus.Completed, session.Status);
            Assert.Equal(completedAt, session.CompletedAtUtc);
            Assert.Equal(VerseReference.Create(1, 7), session.LastPosition);
            Assert.NotNull(session.Duration);
            Assert.Equal(TimeSpan.FromMinutes(30), session.Duration!.Value.Value);
            Assert.IsType<ReadingSessionCompleted>(session.DomainEvents.Last());
        }

        [Fact]
        public void Complete_Twice_Throws()
        {
            var session = NewSession();
            session.Complete(VerseReference.Create(1, 7), StartedAt.AddMinutes(10));

            var ex = Assert.Throws<InvalidOperationException>(() =>
                session.Complete(VerseReference.Create(1, 8), StartedAt.AddMinutes(20)));

            Assert.Equal("This reading session has already been completed.", ex.Message);
        }

        [Fact]
        public void Complete_BeforeStart_Throws()
        {
            var session = NewSession();

            var ex = Assert.Throws<ArgumentException>(() =>
                session.Complete(VerseReference.Create(1, 7), StartedAt.AddMinutes(-1)));

            Assert.Equal("completedAtUtc", ex.ParamName);
            Assert.StartsWith("A session cannot complete before it started.", ex.Message);
            Assert.Equal(ReadingSessionStatus.Started, session.Status);
        }
    }
}
