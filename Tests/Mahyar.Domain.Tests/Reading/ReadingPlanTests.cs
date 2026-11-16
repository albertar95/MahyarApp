using System;
using Mahyar.Domain.Reading;
using Mahyar.Domain.Reading.Events;
using Mahyar.Domain.SharedKernel;
using Xunit;

namespace Mahyar.Domain.Tests.Reading
{
    public class ReadingPlanTests
    {
        private static readonly DateOnly StartDate = new(2026, 1, 1);

        private static ReadingRange ValidRange() =>
            ReadingRange.Create(VerseReference.Create(1, 1), VerseReference.Create(2, 5));

        private static ReadingGoal ValidGoal(DateOnly? deadline = null) =>
            ReadingGoal.Create(ValidRange(), ReadingFrequency.Daily, deadline);

        private static ReadingPlan NewPlan(DateOnly? deadline = null) =>
            ReadingPlan.Create(ReadingPlanId.New(), UserId.New(), ValidGoal(deadline), StartDate);

        [Fact]
        public void Create_RaisesReadingPlanCreated()
        {
            var planId = ReadingPlanId.New();
            var userId = UserId.New();

            var plan = ReadingPlan.Create(planId, userId, ValidGoal(), StartDate);

            var evt = Assert.IsType<ReadingPlanCreated>(Assert.Single(plan.DomainEvents));
            Assert.Equal(planId, evt.ReadingPlanId);
            Assert.Equal(userId, evt.UserId);
            Assert.Equal(ReadingPlanStatus.Active, plan.Status);
        }

        [Fact]
        public void Create_WithNullDeadline_Succeeds()
        {
            var plan = ReadingPlan.Create(ReadingPlanId.New(), UserId.New(), ValidGoal(null), StartDate);

            Assert.Equal(ReadingPlanStatus.Active, plan.Status);
            Assert.Null(plan.Goal.Deadline);
        }

        [Fact]
        public void Create_DeadlineEqualToStartDate_Throws()
        {
            var ex = Assert.Throws<ArgumentException>(() =>
                ReadingPlan.Create(ReadingPlanId.New(), UserId.New(), ValidGoal(StartDate), StartDate));

            Assert.Equal("goal", ex.ParamName);
            Assert.StartsWith("The goal deadline must be after the plan start date.", ex.Message);
        }

        [Fact]
        public void Pause_FromActive_SetsPausedAndRaisesReadingPlanPaused()
        {
            var plan = NewPlan();
            plan.ClearDomainEvents();

            plan.Pause();

            Assert.Equal(ReadingPlanStatus.Paused, plan.Status);
            Assert.IsType<ReadingPlanPaused>(Assert.Single(plan.DomainEvents));
        }

        [Fact]
        public void Pause_WhenPaused_Throws()
        {
            var plan = NewPlan();
            plan.Pause();

            var ex = Assert.Throws<InvalidOperationException>(() => plan.Pause());

            Assert.Equal("Only an active reading plan can be paused.", ex.Message);
        }

        [Fact]
        public void Resume_FromPaused_SetsActiveAndRaisesReadingPlanResumed()
        {
            var plan = NewPlan();
            plan.Pause();
            plan.ClearDomainEvents();

            plan.Resume();

            Assert.Equal(ReadingPlanStatus.Active, plan.Status);
            Assert.IsType<ReadingPlanResumed>(Assert.Single(plan.DomainEvents));
        }

        [Fact]
        public void Resume_WhenActive_Throws()
        {
            var plan = NewPlan();

            var ex = Assert.Throws<InvalidOperationException>(() => plan.Resume());

            Assert.Equal("Only a paused reading plan can be resumed.", ex.Message);
        }

        [Fact]
        public void Cancel_FromActive_RaisesReadingPlanCancelled()
        {
            var plan = NewPlan();
            plan.ClearDomainEvents();

            plan.Cancel();

            Assert.Equal(ReadingPlanStatus.Cancelled, plan.Status);
            Assert.IsType<ReadingPlanCancelled>(Assert.Single(plan.DomainEvents));
        }

        [Fact]
        public void Cancel_FromPaused_Works()
        {
            var plan = NewPlan();
            plan.Pause();

            plan.Cancel();

            Assert.Equal(ReadingPlanStatus.Cancelled, plan.Status);
        }

        [Fact]
        public void Cancel_WhenCancelled_Throws()
        {
            var plan = NewPlan();
            plan.Cancel();

            var ex = Assert.Throws<InvalidOperationException>(() => plan.Cancel());

            Assert.Equal("Only an active or paused reading plan can be cancelled.", ex.Message);
        }

        [Fact]
        public void UpdateGoal_WhenCancelled_Throws()
        {
            var plan = NewPlan();
            plan.Cancel();

            var ex = Assert.Throws<InvalidOperationException>(() => plan.UpdateGoal(ValidGoal()));

            Assert.Equal("A completed or cancelled reading plan cannot be modified.", ex.Message);
        }

        [Fact]
        public void UpdateGoal_WithDeadlineBeforeStart_Throws()
        {
            var plan = NewPlan();
            var badGoal = ValidGoal(new DateOnly(2025, 12, 31));

            var ex = Assert.Throws<ArgumentException>(() => plan.UpdateGoal(badGoal));

            Assert.Equal("newGoal", ex.ParamName);
            Assert.StartsWith("The goal deadline must be after the plan start date.", ex.Message);
        }

        [Fact]
        public void ApplyProgress_At100Percent_SetsCompletedAndRaisesReadingGoalCompleted()
        {
            var plan = NewPlan();
            plan.ClearDomainEvents();

            plan.ApplyProgress(ReadingProgress.Create(VerseReference.Create(2, 5), 100));

            Assert.Equal(ReadingPlanStatus.Completed, plan.Status);
            Assert.Collection(
                plan.DomainEvents,
                e => Assert.IsType<ReadingProgressUpdated>(e),
                e => Assert.IsType<ReadingGoalCompleted>(e));
        }

        [Fact]
        public void Pause_WhenCompleted_Throws()
        {
            var plan = NewPlan();
            plan.ApplyProgress(ReadingProgress.Create(VerseReference.Create(2, 5), 100));

            var ex = Assert.Throws<InvalidOperationException>(() => plan.Pause());

            Assert.Equal("Only an active reading plan can be paused.", ex.Message);
        }
    }
}
