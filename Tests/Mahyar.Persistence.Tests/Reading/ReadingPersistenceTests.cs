using Mahyar.Application.Reading;
using Mahyar.Domain.Reading;
using Mahyar.Domain.SharedKernel;
using Mahyar.Persistence.Reading;
using Mahyar.Persistence.Tests.Fakes;
using Microsoft.EntityFrameworkCore;

namespace Mahyar.Persistence.Tests.Reading
{
    public class ReadingPersistenceTests
    {
        private static MahyarDbContext CreateContext(string databaseName)
        {
            var options = new DbContextOptionsBuilder<MahyarDbContext>()
                .UseInMemoryDatabase(databaseName)
                .Options;

            return new MahyarDbContext(options);
        }

        private static UnitOfWork CreateUnitOfWork(MahyarDbContext context) =>
            new UnitOfWork(context, new FakeDomainEventDispatcher());

        /// <summary>Al-Fatiha 1:1 to 1:7, daily, with a deadline after the start date.</summary>
        private static ReadingPlan NewPlan(UserId userId, DateOnly startDate) =>
            ReadingPlan.Create(
                ReadingPlanId.New(),
                userId,
                ReadingGoal.Create(
                    ReadingRange.Create(VerseReference.Create(1, 1), VerseReference.Create(1, 7)),
                    ReadingFrequency.Daily,
                    startDate.AddDays(30)),
                startDate);

        private static ReadingSession NewSession(UserId userId, ReadingPlanId? planId, DateTime startedAtUtc) =>
            ReadingSession.Start(ReadingSessionId.New(), userId, planId, startedAtUtc);

        /// <summary>Completes a session 30 minutes after its start, with the given last verse.</summary>
        private static void CompleteSession(ReadingSession session, int surah, int verse)
        {
            session.Complete(
                VerseReference.Create(surah, verse),
                session.StartedAtUtc.AddMinutes(30));
        }

        [Fact]
        public async Task Plan_round_trips_its_goal_range_frequency_deadline_status_start_and_progress()
        {
            var databaseName = Guid.NewGuid().ToString();
            var userId = UserId.New();
            var plan = NewPlan(userId, new DateOnly(2026, 11, 1));

            using (var writeContext = CreateContext(databaseName))
            {
                new ReadingPlanRepository(writeContext).Add(plan);
                await CreateUnitOfWork(writeContext).SaveChangesAsync(CancellationToken.None);
            }

            using var readContext = CreateContext(databaseName);
            var loaded = await new ReadingPlanRepository(readContext)
                .GetByIdAsync(plan.Id, CancellationToken.None);

            Assert.NotNull(loaded);
            Assert.Equal(userId, loaded!.UserId);
            Assert.Equal(VerseReference.Create(1, 1), loaded.Goal.Target.From);
            Assert.Equal(VerseReference.Create(1, 7), loaded.Goal.Target.To);
            Assert.Equal(ReadingFrequency.Daily, loaded.Goal.Frequency);
            Assert.Equal(new DateOnly(2026, 12, 1), loaded.Goal.Deadline);
            Assert.Equal(ReadingPlanStatus.Active, loaded.Status);
            Assert.Equal(new DateOnly(2026, 11, 1), loaded.StartDate);
            Assert.Null(loaded.Progress.CurrentPosition);
            Assert.Equal(0, loaded.Progress.PercentageComplete);
        }

        [Fact]
        public async Task Plan_progress_update_round_trips_the_current_position_and_percentage()
        {
            var databaseName = Guid.NewGuid().ToString();
            var plan = NewPlan(UserId.New(), new DateOnly(2026, 11, 1));

            using (var writeContext = CreateContext(databaseName))
            {
                new ReadingPlanRepository(writeContext).Add(plan);
                await CreateUnitOfWork(writeContext).SaveChangesAsync(CancellationToken.None);
            }

            using (var updateContext = CreateContext(databaseName))
            {
                var tracked = await new ReadingPlanRepository(updateContext)
                    .GetByIdAsync(plan.Id, CancellationToken.None);
                tracked!.ApplyProgress(ReadingProgress.Create(VerseReference.Create(1, 3), 42.5));
                await CreateUnitOfWork(updateContext).SaveChangesAsync(CancellationToken.None);
            }

            using var readContext = CreateContext(databaseName);
            var loaded = await new ReadingPlanRepository(readContext)
                .GetByIdAsync(plan.Id, CancellationToken.None);

            Assert.NotNull(loaded);
            Assert.Equal(VerseReference.Create(1, 3), loaded!.Progress.CurrentPosition);
            Assert.Equal(42.5, loaded.Progress.PercentageComplete);
            Assert.Equal(ReadingPlanStatus.Active, loaded.Status);
        }

        [Fact]
        public async Task Session_linked_to_a_plan_round_trips_and_completes_with_its_last_position()
        {
            var databaseName = Guid.NewGuid().ToString();
            var userId = UserId.New();
            var plan = NewPlan(userId, new DateOnly(2026, 11, 1));
            var session = NewSession(userId, plan.Id, new DateTime(2026, 11, 2, 9, 0, 0, DateTimeKind.Utc));

            using (var writeContext = CreateContext(databaseName))
            {
                new ReadingPlanRepository(writeContext).Add(plan);
                new ReadingSessionRepository(writeContext).Add(session);
                await CreateUnitOfWork(writeContext).SaveChangesAsync(CancellationToken.None);
            }

            var completedAtUtc = new DateTime(2026, 11, 2, 9, 45, 0, DateTimeKind.Utc);
            using (var completeContext = CreateContext(databaseName))
            {
                var tracked = await new ReadingSessionRepository(completeContext)
                    .GetByIdAsync(session.Id, CancellationToken.None);
                tracked!.Complete(VerseReference.Create(1, 5), completedAtUtc);
                await CreateUnitOfWork(completeContext).SaveChangesAsync(CancellationToken.None);
            }

            using var readContext = CreateContext(databaseName);
            var loaded = await new ReadingSessionRepository(readContext)
                .GetByIdAsync(session.Id, CancellationToken.None);

            Assert.NotNull(loaded);
            Assert.Equal(userId, loaded!.UserId);
            Assert.Equal(plan.Id, loaded.ReadingPlanId);
            Assert.Equal(ReadingSessionStatus.Completed, loaded.Status);
            Assert.Equal(VerseReference.Create(1, 5), loaded.LastPosition);
            Assert.Equal(completedAtUtc, loaded.CompletedAtUtc);
            Assert.Equal(DateTimeKind.Utc, loaded.StartedAtUtc.Kind);
            Assert.Equal(DateTimeKind.Utc, loaded.CompletedAtUtc!.Value.Kind);
        }

        [Fact]
        public async Task ReadingSessionRepository_GetByIdAsync_returns_null_for_an_unknown_id()
        {
            var databaseName = Guid.NewGuid().ToString();
            var userId = UserId.New();
            using (var writeContext = CreateContext(databaseName))
            {
                new ReadingSessionRepository(writeContext).Add(
                    NewSession(userId, null, new DateTime(2026, 11, 2, 9, 0, 0, DateTimeKind.Utc)));
                await CreateUnitOfWork(writeContext).SaveChangesAsync(CancellationToken.None);
            }

            using var readContext = CreateContext(databaseName);
            var loaded = await new ReadingSessionRepository(readContext)
                .GetByIdAsync(ReadingSessionId.New(), CancellationToken.None);

            Assert.Null(loaded);
        }

        [Fact]
        public async Task ReadingPlanRepository_GetByIdAsync_returns_null_for_an_unknown_id()
        {
            var databaseName = Guid.NewGuid().ToString();
            using (var writeContext = CreateContext(databaseName))
            {
                new ReadingPlanRepository(writeContext).Add(NewPlan(UserId.New(), new DateOnly(2026, 11, 1)));
                await CreateUnitOfWork(writeContext).SaveChangesAsync(CancellationToken.None);
            }

            using var readContext = CreateContext(databaseName);
            var loaded = await new ReadingPlanRepository(readContext)
                .GetByIdAsync(ReadingPlanId.New(), CancellationToken.None);

            Assert.Null(loaded);
        }

        [Fact]
        public async Task Progress_without_a_plan_id_returns_only_the_users_own_plans_ordered_by_start_date_with_their_completed_count()
        {
            var databaseName = Guid.NewGuid().ToString();
            var alice = UserId.New();
            var bob = UserId.New();

            // Alice's later plan is saved first, so the ordering is not the insertion order.
            var alicesLaterPlan = NewPlan(alice, new DateOnly(2026, 11, 10));
            var alicesEarlierPlan = NewPlan(alice, new DateOnly(2026, 11, 1));
            var bobsPlan = NewPlan(bob, new DateOnly(2026, 11, 5));

            var aliceCompleted1 = NewSession(alice, alicesEarlierPlan.Id, new DateTime(2026, 11, 2, 8, 0, 0, DateTimeKind.Utc));
            var aliceCompleted2 = NewSession(alice, null, new DateTime(2026, 11, 3, 8, 0, 0, DateTimeKind.Utc));
            var aliceStarted = NewSession(alice, alicesLaterPlan.Id, new DateTime(2026, 11, 4, 8, 0, 0, DateTimeKind.Utc));
            var bobCompleted = NewSession(bob, bobsPlan.Id, new DateTime(2026, 11, 6, 8, 0, 0, DateTimeKind.Utc));

            CompleteSession(aliceCompleted1, 1, 2);
            CompleteSession(aliceCompleted2, 1, 3);
            CompleteSession(bobCompleted, 1, 4);

            using (var writeContext = CreateContext(databaseName))
            {
                var plans = new ReadingPlanRepository(writeContext);
                plans.Add(alicesLaterPlan);
                plans.Add(alicesEarlierPlan);
                plans.Add(bobsPlan);

                var sessions = new ReadingSessionRepository(writeContext);
                sessions.Add(aliceCompleted1);
                sessions.Add(aliceCompleted2);
                sessions.Add(aliceStarted);
                sessions.Add(bobCompleted);

                await CreateUnitOfWork(writeContext).SaveChangesAsync(CancellationToken.None);
            }

            using var readContext = CreateContext(databaseName);
            var result = await new ReadingProgressQueries(readContext)
                .GetAsync(alice, null, CancellationToken.None);

            Assert.NotNull(result);
            Assert.Equal(2, result!.CompletedSessions);
            Assert.Collection(
                result.Plans,
                first => Assert.Equal(alicesEarlierPlan.Id.Value, first.PlanId),
                second => Assert.Equal(alicesLaterPlan.Id.Value, second.PlanId));
            Assert.All(result.Plans, plan => Assert.Equal("Active", plan.Status));
        }

        [Fact]
        public async Task Progress_with_another_users_plan_id_returns_null()
        {
            var databaseName = Guid.NewGuid().ToString();
            var bobsPlan = NewPlan(UserId.New(), new DateOnly(2026, 11, 1));
            using (var writeContext = CreateContext(databaseName))
            {
                new ReadingPlanRepository(writeContext).Add(bobsPlan);
                await CreateUnitOfWork(writeContext).SaveChangesAsync(CancellationToken.None);
            }

            using var readContext = CreateContext(databaseName);
            var result = await new ReadingProgressQueries(readContext)
                .GetAsync(UserId.New(), bobsPlan.Id, CancellationToken.None);

            Assert.Null(result);
        }

        [Fact]
        public async Task Progress_with_own_plan_id_counts_only_the_completed_sessions_linked_to_that_plan()
        {
            var databaseName = Guid.NewGuid().ToString();
            var alice = UserId.New();
            var planOne = NewPlan(alice, new DateOnly(2026, 11, 1));
            var planTwo = NewPlan(alice, new DateOnly(2026, 11, 5));

            var completedOnPlanOne1 = NewSession(alice, planOne.Id, new DateTime(2026, 11, 2, 8, 0, 0, DateTimeKind.Utc));
            var completedOnPlanOne2 = NewSession(alice, planOne.Id, new DateTime(2026, 11, 3, 8, 0, 0, DateTimeKind.Utc));
            var completedOnPlanTwo = NewSession(alice, planTwo.Id, new DateTime(2026, 11, 6, 8, 0, 0, DateTimeKind.Utc));
            var completedWithoutPlan = NewSession(alice, null, new DateTime(2026, 11, 7, 8, 0, 0, DateTimeKind.Utc));
            var startedOnPlanOne = NewSession(alice, planOne.Id, new DateTime(2026, 11, 8, 8, 0, 0, DateTimeKind.Utc));

            CompleteSession(completedOnPlanOne1, 1, 2);
            CompleteSession(completedOnPlanOne2, 1, 3);
            CompleteSession(completedOnPlanTwo, 1, 4);
            CompleteSession(completedWithoutPlan, 1, 5);

            using (var writeContext = CreateContext(databaseName))
            {
                var plans = new ReadingPlanRepository(writeContext);
                plans.Add(planOne);
                plans.Add(planTwo);

                var sessions = new ReadingSessionRepository(writeContext);
                sessions.Add(completedOnPlanOne1);
                sessions.Add(completedOnPlanOne2);
                sessions.Add(completedOnPlanTwo);
                sessions.Add(completedWithoutPlan);
                sessions.Add(startedOnPlanOne);

                await CreateUnitOfWork(writeContext).SaveChangesAsync(CancellationToken.None);
            }

            using var readContext = CreateContext(databaseName);
            var result = await new ReadingProgressQueries(readContext)
                .GetAsync(alice, planOne.Id, CancellationToken.None);

            Assert.NotNull(result);
            Assert.Equal(2, result!.CompletedSessions);
            var onlyPlan = Assert.Single(result.Plans);
            Assert.Equal(planOne.Id.Value, onlyPlan.PlanId);
        }

        [Fact]
        public async Task Progress_for_a_new_plan_has_no_current_position_and_reports_the_goal_range()
        {
            var databaseName = Guid.NewGuid().ToString();
            var alice = UserId.New();
            var plan = NewPlan(alice, new DateOnly(2026, 11, 1));
            using (var writeContext = CreateContext(databaseName))
            {
                new ReadingPlanRepository(writeContext).Add(plan);
                await CreateUnitOfWork(writeContext).SaveChangesAsync(CancellationToken.None);
            }

            using var readContext = CreateContext(databaseName);
            var result = await new ReadingProgressQueries(readContext)
                .GetAsync(alice, plan.Id, CancellationToken.None);

            Assert.NotNull(result);
            Assert.Equal(0, result!.CompletedSessions);
            var row = Assert.Single(result.Plans);
            Assert.Null(row.CurrentSurah);
            Assert.Null(row.CurrentVerse);
            Assert.Equal(0.0, row.Percentage);
            Assert.Equal(1, row.FromSurah);
            Assert.Equal(1, row.FromVerse);
            Assert.Equal(1, row.ToSurah);
            Assert.Equal(7, row.ToVerse);
            Assert.Equal(new DateOnly(2026, 12, 1), row.Deadline);
        }
    }
}
