using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Mahyar.Application.Common;
using Mahyar.Domain.Reading;
using Mahyar.Domain.Reading.Services;
using Mahyar.Domain.SharedKernel;

namespace Mahyar.Application.Reading.Uc22UpdateReadingPlan
{
    /// <summary>UC-22 Update Reading Plan. Orchestration only; business rules stay in the Domain.</summary>
    public sealed class Uc22UpdateReadingPlanHandler : ICommandHandler<Uc22UpdateReadingPlanCommand, Uc22UpdateReadingPlanResult>
    {
        private readonly IReadingPlanRepository _plans;
        private readonly IUnitOfWork _unitOfWork;
        private readonly ReadingScheduleService _scheduleService;
        private readonly TimeProvider _timeProvider;

        public Uc22UpdateReadingPlanHandler(
            IReadingPlanRepository plans,
            IUnitOfWork unitOfWork,
            ReadingScheduleService scheduleService,
            TimeProvider timeProvider)
        {
            _plans = plans;
            _unitOfWork = unitOfWork;
            _scheduleService = scheduleService;
            _timeProvider = timeProvider;
        }

        public async Task<Uc22UpdateReadingPlanResult> HandleAsync(Uc22UpdateReadingPlanCommand command, CancellationToken cancellationToken)
        {
            // (a) load the plan; a missing plan and another user's plan get the same answer
            var caller = UserId.From(command.UserId);
            var plan = await _plans.GetByIdAsync(ReadingPlanId.From(command.PlanId), cancellationToken);

            if (plan is null || plan.UserId != caller)
                throw new NotFoundException("reading.plan_not_found", "The reading plan was not found.");

            // (b) build the new goal from the requested changes
            var from = VerseReference.Create(command.FromSurah, command.FromVerse);
            var to = VerseReference.Create(command.ToSurah, command.ToVerse);
            var target = ReadingRange.Create(from, to);
            var frequency = ParseFrequency(command.Frequency);
            var goal = ReadingGoal.Create(target, frequency, command.Deadline);

            // (c) recalculate the schedule from today (UTC) against the plan's current progress
            var today = DateOnly.FromDateTime(_timeProvider.GetUtcNow().UtcDateTime);
            var schedule = _scheduleService.Recalculate(goal, plan.Progress, today);

            // (d) apply the goal; a completed or cancelled plan raises InvalidOperationException
            plan.UpdateGoal(goal);

            // (e) save the changes
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            return new Uc22UpdateReadingPlanResult(plan.Id.Value, ToDtos(schedule));
        }

        private static ReadingFrequency ParseFrequency(string value)
        {
            if (Enum.TryParse<ReadingFrequency>(value, ignoreCase: true, out var frequency) && Enum.IsDefined(frequency))
                return frequency;

            throw new ValidationException("reading.invalid_frequency", "The reading frequency is not valid.");
        }

        private static IReadOnlyList<ScheduledReadingDto> ToDtos(IReadOnlyList<ScheduledReading> schedule)
        {
            var dtos = new List<ScheduledReadingDto>(schedule.Count);

            foreach (var slot in schedule)
            {
                dtos.Add(new ScheduledReadingDto(
                    slot.Date,
                    slot.Range.From.Surah.Value,
                    slot.Range.From.Verse.Value,
                    slot.Range.To.Surah.Value,
                    slot.Range.To.Verse.Value));
            }

            return dtos;
        }
    }
}
