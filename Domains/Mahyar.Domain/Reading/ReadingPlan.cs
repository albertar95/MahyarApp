using System;
using Mahyar.Domain.Common;
using Mahyar.Domain.Reading.Events;
using Mahyar.Domain.SharedKernel;

namespace Mahyar.Domain.Reading
{
    public enum ReadingPlanStatus
    {
        Active = 1,
        Completed = 2,
        Paused = 3,
        Cancelled = 4
    }

    /// <summary>
    /// UC-21/UC-22/UC-25 — a user's structured Quran reading plan: a goal, a schedule,
    /// and the accumulated progress toward it. Recalculating the schedule when the plan
    /// changes is delegated to a Domain Service (ReadingScheduleService) at the
    /// application layer rather than embedded here, since scheduling logic is
    /// independent of the aggregate's own invariants.
    /// </summary>
    public sealed class ReadingPlan : AggregateRoot<ReadingPlanId>
    {
        public UserId UserId { get; private set; }
        public ReadingGoal Goal { get; private set; }
        public ReadingProgress Progress { get; private set; }
        public DateOnly StartDate { get; private set; }
        public ReadingPlanStatus Status { get; private set; }

        private ReadingPlan(
            ReadingPlanId id,
            UserId userId,
            ReadingGoal goal,
            DateOnly startDate)
            : base(id)
        {
            UserId = userId;
            Goal = goal;
            StartDate = startDate;
            Progress = ReadingProgress.NotStarted();
            Status = ReadingPlanStatus.Active;
        }

        public static ReadingPlan Create(
            ReadingPlanId id,
            UserId userId,
            ReadingGoal goal,
            DateOnly startDate)
        {
            var plan = new ReadingPlan(id, userId, goal, startDate);

            plan.RaiseDomainEvent(new ReadingPlanCreated(id, userId));

            return plan;
        }

        /// <summary>UC-22 — Update Reading Plan. The recalculated goal is supplied by the caller
        /// (typically produced by ReadingScheduleService) rather than computed here.</summary>
        public void UpdateGoal(ReadingGoal newGoal)
        {
            EnsureNotCompleted();

            Goal = newGoal;

            RaiseDomainEvent(new ReadingPlanUpdated(Id));
        }

        public void Pause()
        {
            EnsureNotCompleted();
            Status = ReadingPlanStatus.Paused;
        }

        public void Resume()
        {
            EnsureNotCompleted();
            Status = ReadingPlanStatus.Active;
        }

        /// <summary>
        /// Applied by the application layer when a linked ReadingSession completes.
        /// ReadingPlan and ReadingSession are separate aggregates (independent
        /// lifecycles per Entities.txt), so this is invoked from outside rather than
        /// through a direct object reference.
        /// </summary>
        public void ApplyProgress(ReadingProgress progress)
        {
            EnsureNotCompleted();

            Progress = progress;

            RaiseDomainEvent(new ReadingProgressUpdated(Id, progress));

            if (progress.IsComplete)
            {
                Status = ReadingPlanStatus.Completed;
                RaiseDomainEvent(new ReadingGoalCompleted(Id, UserId));
            }
        }

        private void EnsureNotCompleted()
        {
            if (Status == ReadingPlanStatus.Completed)
                throw new InvalidOperationException("A completed reading plan cannot be modified.");
        }
    }
}
