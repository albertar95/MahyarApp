using System;
using System.Collections.Generic;
using System.Threading;
using Mahyar.Application.Common;
using Mahyar.Application.Reading.Uc24CompleteReadingSession;
using Mahyar.Application.Tests.Fakes;
using Mahyar.Domain.Reading;
using Mahyar.Domain.Reading.Events;
using Mahyar.Domain.Reading.Services;
using Mahyar.Domain.SharedKernel;

namespace Mahyar.Application.Tests.Reading
{
    public class Uc24CompleteReadingSessionHandlerTests
    {
        private static readonly Guid UserGuid = new("22222222-2222-2222-2222-222222222222");
        private static readonly Guid OtherUserGuid = new("33333333-3333-3333-3333-333333333333");
        private static readonly Guid PlanGuid = new("44444444-4444-4444-4444-444444444444");
        private static readonly Guid SessionGuid = new("55555555-5555-5555-5555-555555555555");
        private static readonly DateTimeOffset Now = new(2026, 1, 1, 9, 0, 0, TimeSpan.Zero);
        private static readonly DateTime StartedAt = new(2026, 1, 1, 8, 0, 0, DateTimeKind.Utc);

        private readonly List<string> _calls = new List<string>();
        private readonly FakeReadingSessionRepository _sessions;
        private readonly FakeReadingPlanRepository _plans;
        private readonly FakeUnitOfWork _unitOfWork;
        private readonly Uc24CompleteReadingSessionHandler _handler;

        public Uc24CompleteReadingSessionHandlerTests()
        {
            _sessions = new FakeReadingSessionRepository(_calls);
            _plans = new FakeReadingPlanRepository(_calls);
            _unitOfWork = new FakeUnitOfWork(_calls);
            var calculator = new ReadingProgressCalculator(new FakeQuranStructure());
            _handler = new Uc24CompleteReadingSessionHandler(
                _sessions, _plans, _unitOfWork, calculator, new ReadingFixedTimeProvider(Now));
        }

        /// <summary>A plan owned by the given user, reading Surah 1 verses 1 to 7 daily.</summary>
        private static ReadingPlan PlanOwnedBy(Guid owner)
        {
            var goal = ReadingGoal.Create(
                ReadingRange.Create(VerseReference.Create(1, 1), VerseReference.Create(1, 7)),
                ReadingFrequency.Daily,
                new DateOnly(2026, 1, 10));

            return ReadingPlan.Create(ReadingPlanId.From(PlanGuid), UserId.From(owner), goal, new DateOnly(2026, 1, 1));
        }

        /// <summary>A started session for the given user, optionally linked to the plan, and stored without logging.</summary>
        private ReadingSession SeedSession(Guid owner, bool linkedToPlan)
        {
            var session = ReadingSession.Start(
                ReadingSessionId.From(SessionGuid),
                UserId.From(owner),
                linkedToPlan ? ReadingPlanId.From(PlanGuid) : null,
                StartedAt);

            _sessions.Seed(session);
            return session;
        }

        private static Uc24CompleteReadingSessionCommand Command(Guid user, int surah, int verse) =>
            new(user, SessionGuid, surah, verse);

        [Fact]
        public async Task Completes_the_session_and_returns_the_plan_percentage()
        {
            var plan = PlanOwnedBy(UserGuid);
            _plans.Seed(plan);
            var session = SeedSession(UserGuid, linkedToPlan: true);

            var result = await _handler.HandleAsync(Command(UserGuid, 1, 3), CancellationToken.None);

            Assert.Equal(SessionGuid, result.SessionId);
            Assert.Equal(42.86, result.PlanPercentage);
            Assert.Equal(ReadingSessionStatus.Completed, session.Status);
            Assert.Equal(42.86, plan.Progress.PercentageComplete);
            Assert.Equal(new[] { "GetSessionById", "GetById", "SaveChanges" }, _calls);
        }

        [Fact]
        public async Task Completing_at_the_end_of_the_target_completes_the_plan_and_raises_ReadingGoalCompleted()
        {
            var plan = PlanOwnedBy(UserGuid);
            _plans.Seed(plan);
            SeedSession(UserGuid, linkedToPlan: true);

            var result = await _handler.HandleAsync(Command(UserGuid, 1, 7), CancellationToken.None);

            Assert.Equal(100.0, result.PlanPercentage);
            Assert.Equal(ReadingPlanStatus.Completed, plan.Status);
            Assert.Contains(plan.DomainEvents, e => e is ReadingGoalCompleted);
        }

        [Fact]
        public async Task Session_without_a_plan_returns_null_percentage_and_does_not_load_a_plan()
        {
            SeedSession(UserGuid, linkedToPlan: false);

            var result = await _handler.HandleAsync(Command(UserGuid, 1, 3), CancellationToken.None);

            Assert.Null(result.PlanPercentage);
            Assert.Equal(new[] { "GetSessionById", "SaveChanges" }, _calls);
        }

        [Fact]
        public async Task Cancelled_plan_is_skipped_and_returns_null_percentage()
        {
            var plan = PlanOwnedBy(UserGuid);
            plan.Cancel();
            _plans.Seed(plan);
            var session = SeedSession(UserGuid, linkedToPlan: true);

            var result = await _handler.HandleAsync(Command(UserGuid, 1, 3), CancellationToken.None);

            Assert.Null(result.PlanPercentage);
            Assert.Equal(ReadingPlanStatus.Cancelled, plan.Status);
            Assert.Equal(0.0, plan.Progress.PercentageComplete);
            Assert.Equal(ReadingSessionStatus.Completed, session.Status);
            Assert.Single(_calls, c => c == "SaveChanges");
        }

        [Fact]
        public async Task Another_users_session_throws_session_not_found_and_is_not_completed()
        {
            var session = SeedSession(OtherUserGuid, linkedToPlan: false);

            var ex = await Assert.ThrowsAsync<NotFoundException>(
                () => _handler.HandleAsync(Command(UserGuid, 1, 3), CancellationToken.None));

            Assert.Equal("reading.session_not_found", ex.Code);
            Assert.Equal(ReadingSessionStatus.Started, session.Status);
            Assert.Equal(new[] { "GetSessionById" }, _calls);
        }

        [Fact]
        public async Task Completing_twice_throws_InvalidOperationException_and_saves_only_once()
        {
            _plans.Seed(PlanOwnedBy(UserGuid));
            SeedSession(UserGuid, linkedToPlan: true);

            await _handler.HandleAsync(Command(UserGuid, 1, 3), CancellationToken.None);

            await Assert.ThrowsAsync<InvalidOperationException>(
                () => _handler.HandleAsync(Command(UserGuid, 1, 5), CancellationToken.None));

            Assert.Single(_calls, c => c == "SaveChanges");
        }
    }
}
