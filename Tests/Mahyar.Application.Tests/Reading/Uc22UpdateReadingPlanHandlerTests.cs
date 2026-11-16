using System;
using System.Collections.Generic;
using System.Threading;
using Mahyar.Application.Common;
using Mahyar.Application.Reading;
using Mahyar.Application.Reading.Uc22UpdateReadingPlan;
using Mahyar.Application.Tests.Fakes;
using Mahyar.Domain.Reading;
using Mahyar.Domain.Reading.Events;
using Mahyar.Domain.Reading.Services;
using Mahyar.Domain.SharedKernel;

namespace Mahyar.Application.Tests.Reading
{
    public class Uc22UpdateReadingPlanHandlerTests
    {
        private static readonly Guid UserGuid = new("22222222-2222-2222-2222-222222222222");
        private static readonly Guid OtherUserGuid = new("33333333-3333-3333-3333-333333333333");
        private static readonly Guid PlanGuid = new("44444444-4444-4444-4444-444444444444");
        private static readonly DateOnly StartDate = new(2026, 1, 1);
        private static readonly DateOnly OriginalDeadline = new(2026, 1, 10);

        private readonly List<string> _calls = new List<string>();
        private readonly FakeReadingPlanRepository _plans;
        private readonly FakeUnitOfWork _unitOfWork;
        private readonly Uc22UpdateReadingPlanHandler _handler;

        public Uc22UpdateReadingPlanHandlerTests()
        {
            _plans = new FakeReadingPlanRepository(_calls);
            _unitOfWork = new FakeUnitOfWork(_calls);
            var scheduleService = new ReadingScheduleService(new FakeQuranStructure());
            var timeProvider = new ReadingFixedTimeProvider(new DateTimeOffset(2026, 1, 1, 9, 0, 0, TimeSpan.Zero));
            _handler = new Uc22UpdateReadingPlanHandler(_plans, _unitOfWork, scheduleService, timeProvider);
        }

        /// <summary>A plan owned by UserGuid, reading Surah 1 verses 1 to 7 daily, due 2026-01-10.</summary>
        private static ReadingPlan ExistingPlan()
        {
            var goal = ReadingGoal.Create(
                ReadingRange.Create(VerseReference.Create(1, 1), VerseReference.Create(1, 7)),
                ReadingFrequency.Daily,
                OriginalDeadline);

            return ReadingPlan.Create(ReadingPlanId.From(PlanGuid), UserId.From(UserGuid), goal, StartDate);
        }

        /// <summary>Surah 1 verses 1 to 7, daily, due 2026-01-03. Recalculated from 2026-01-01 this gives three slots.</summary>
        private static Uc22UpdateReadingPlanCommand ValidCommand() =>
            new(UserGuid, PlanGuid, 1, 1, 1, 7, "daily", new DateOnly(2026, 1, 3));

        [Fact]
        public async Task Happy_path_returns_the_recalculated_schedule_and_saves_once()
        {
            var plan = ExistingPlan();
            _plans.Seed(plan);

            var result = await _handler.HandleAsync(ValidCommand(), CancellationToken.None);

            var expected = new[]
            {
                new ScheduledReadingDto(new DateOnly(2026, 1, 1), 1, 1, 1, 3),
                new ScheduledReadingDto(new DateOnly(2026, 1, 2), 1, 4, 1, 5),
                new ScheduledReadingDto(new DateOnly(2026, 1, 3), 1, 6, 1, 7),
            };
            Assert.Equal(PlanGuid, result.PlanId);
            Assert.Equal(expected, result.Schedule);
            Assert.Equal(new[] { "GetById", "SaveChanges" }, _calls);
        }

        [Fact]
        public async Task Happy_path_applies_the_new_goal_and_raises_ReadingPlanUpdated()
        {
            var plan = ExistingPlan();
            _plans.Seed(plan);

            await _handler.HandleAsync(ValidCommand(), CancellationToken.None);

            Assert.Equal(new DateOnly(2026, 1, 3), plan.Goal.Deadline);
            Assert.Contains(plan.DomainEvents, e => e is ReadingPlanUpdated);
        }

        [Fact]
        public async Task Missing_plan_throws_NotFoundException_with_plan_not_found()
        {
            var ex = await Assert.ThrowsAsync<NotFoundException>(
                () => _handler.HandleAsync(ValidCommand(), CancellationToken.None));

            Assert.Equal("reading.plan_not_found", ex.Code);
            Assert.Equal("The reading plan was not found.", ex.Message);
            Assert.Equal(new[] { "GetById" }, _calls);
        }

        [Fact]
        public async Task Another_users_plan_throws_NotFoundException_and_is_left_unchanged()
        {
            var plan = ExistingPlan();
            _plans.Seed(plan);

            var ex = await Assert.ThrowsAsync<NotFoundException>(
                () => _handler.HandleAsync(ValidCommand() with { UserId = OtherUserGuid }, CancellationToken.None));

            Assert.Equal("reading.plan_not_found", ex.Code);
            Assert.Equal(OriginalDeadline, plan.Goal.Deadline);
            Assert.DoesNotContain("SaveChanges", _calls);
        }

        [Fact]
        public async Task Cancelled_plan_throws_InvalidOperationException_and_is_not_saved()
        {
            var plan = ExistingPlan();
            plan.Cancel();
            _plans.Seed(plan);

            await Assert.ThrowsAsync<InvalidOperationException>(
                () => _handler.HandleAsync(ValidCommand(), CancellationToken.None));

            Assert.Equal(OriginalDeadline, plan.Goal.Deadline);
            Assert.DoesNotContain("SaveChanges", _calls);
        }
    }
}
