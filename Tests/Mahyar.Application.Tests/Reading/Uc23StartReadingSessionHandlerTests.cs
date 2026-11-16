using System;
using System.Collections.Generic;
using System.Threading;
using Mahyar.Application.Common;
using Mahyar.Application.Reading.Uc23StartReadingSession;
using Mahyar.Application.Tests.Fakes;
using Mahyar.Domain.Reading;
using Mahyar.Domain.Reading.Events;
using Mahyar.Domain.SharedKernel;

namespace Mahyar.Application.Tests.Reading
{
    public class Uc23StartReadingSessionHandlerTests
    {
        private static readonly Guid UserGuid = new("22222222-2222-2222-2222-222222222222");
        private static readonly Guid OtherUserGuid = new("33333333-3333-3333-3333-333333333333");
        private static readonly Guid PlanGuid = new("44444444-4444-4444-4444-444444444444");
        private static readonly DateTimeOffset Now = new(2026, 1, 1, 9, 0, 0, TimeSpan.Zero);

        private readonly List<string> _calls = new List<string>();
        private readonly FakeReadingSessionRepository _sessions;
        private readonly FakeReadingPlanRepository _plans;
        private readonly FakeUnitOfWork _unitOfWork;
        private readonly Uc23StartReadingSessionHandler _handler;

        public Uc23StartReadingSessionHandlerTests()
        {
            _sessions = new FakeReadingSessionRepository(_calls);
            _plans = new FakeReadingPlanRepository(_calls);
            _unitOfWork = new FakeUnitOfWork(_calls);
            _handler = new Uc23StartReadingSessionHandler(_sessions, _plans, _unitOfWork, new ReadingFixedTimeProvider(Now));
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

        [Fact]
        public async Task Without_plan_starts_an_unlinked_session_and_saves_once()
        {
            var result = await _handler.HandleAsync(new Uc23StartReadingSessionCommand(UserGuid, null), CancellationToken.None);

            Assert.Equal(new[] { "AddSession", "SaveChanges" }, _calls);

            var session = Assert.Single(_sessions.Added);
            Assert.Equal(result.SessionId, session.Id.Value);
            Assert.Equal(UserGuid, session.UserId.Value);
            Assert.Null(session.ReadingPlanId);
            Assert.Equal(ReadingSessionStatus.Started, session.Status);
            Assert.Equal(Now.UtcDateTime, session.StartedAtUtc);
            Assert.IsType<ReadingSessionStarted>(Assert.Single(session.DomainEvents));
        }

        [Fact]
        public async Task With_own_plan_links_the_session_to_the_plan()
        {
            var plan = PlanOwnedBy(UserGuid);
            _plans.Seed(plan);

            await _handler.HandleAsync(new Uc23StartReadingSessionCommand(UserGuid, PlanGuid), CancellationToken.None);

            Assert.Equal(new[] { "GetById", "AddSession", "SaveChanges" }, _calls);

            var session = Assert.Single(_sessions.Added);
            Assert.Equal(plan.Id, session.ReadingPlanId);
        }

        [Fact]
        public async Task With_another_users_plan_throws_plan_not_found_and_saves_nothing()
        {
            _plans.Seed(PlanOwnedBy(OtherUserGuid));

            var ex = await Assert.ThrowsAsync<NotFoundException>(
                () => _handler.HandleAsync(new Uc23StartReadingSessionCommand(UserGuid, PlanGuid), CancellationToken.None));

            Assert.Equal("reading.plan_not_found", ex.Code);
            Assert.Equal(new[] { "GetById" }, _calls);
            Assert.Empty(_sessions.Added);
        }
    }
}
