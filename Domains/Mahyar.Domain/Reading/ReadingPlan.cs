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

        // EF Core materialisation only.
        private ReadingPlan()
            : base(default)
        {
            Goal = null!;
            Progress = null!;
        }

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
            EnsureDeadlineAfterStart(goal, startDate, "goal");

            var plan = new ReadingPlan(id, userId, goal, startDate);

            plan.RaiseDomainEvent(new ReadingPlanCreated(id, userId));

            return plan;
        }

        /// <summary>UC-22 — Update Reading Plan. The recalculated goal is supplied by the caller
        /// (typically produced by ReadingScheduleService) rather than computed here.</summary>
        public void UpdateGoal(ReadingGoal newGoal)
        {
            EnsureModifiable();
            EnsureDeadlineAfterStart(newGoal, StartDate, "newGoal");

            Goal = newGoal;

            RaiseDomainEvent(new ReadingPlanUpdated(Id));
        }

        /// <summary>UC-22 — Pause Reading Plan. Only an active plan can be paused.</summary>
        public void Pause()
        {
            if (Status != ReadingPlanStatus.Active)
                throw new InvalidOperationException("Only an active reading plan can be paused.");

            Status = ReadingPlanStatus.Paused;

            RaiseDomainEvent(new ReadingPlanPaused(Id));
        }

        /// <summary>UC-22 — Resume Reading Plan. Only a paused plan can be resumed.</summary>
        public void Resume()
        {
            if (Status != ReadingPlanStatus.Paused)
                throw new InvalidOperationException("Only a paused reading plan can be resumed.");

            Status = ReadingPlanStatus.Active;

            RaiseDomainEvent(new ReadingPlanResumed(Id));
        }

        /// <summary>UC-22 — Cancel Reading Plan. Allowed from Active or Paused; Cancelled is terminal.</summary>
        public void Cancel()
        {
            if (Status is not (ReadingPlanStatus.Active or ReadingPlanStatus.Paused))
                throw new InvalidOperationException("Only an active or paused reading plan can be cancelled.");

            Status = ReadingPlanStatus.Cancelled;

            RaiseDomainEvent(new ReadingPlanCancelled(Id, UserId));
        }

        /// <summary>
        /// Applied by the application layer when a linked ReadingSession completes.
        /// ReadingPlan and ReadingSession are separate aggregates (independent
        /// lifecycles per Entities.txt), so this is invoked from outside rather than
        /// through a direct object reference.
        /// </summary>
        public void ApplyProgress(ReadingProgress progress)
        {
            EnsureModifiable();

            Progress = progress;

            RaiseDomainEvent(new ReadingProgressUpdated(Id, progress));

            if (progress.IsComplete)
            {
                Status = ReadingPlanStatus.Completed;
                RaiseDomainEvent(new ReadingGoalCompleted(Id, UserId));
            }
        }

        private void EnsureModifiable()
        {
            if (Status is ReadingPlanStatus.Completed or ReadingPlanStatus.Cancelled)
                throw new InvalidOperationException("A completed or cancelled reading plan cannot be modified.");
        }

        private static void EnsureDeadlineAfterStart(ReadingGoal goal, DateOnly startDate, string paramName)
        {
            if (goal.Deadline is { } deadline && deadline <= startDate)
                throw new ArgumentException("The goal deadline must be after the plan start date.", paramName);
        }
    }
}
