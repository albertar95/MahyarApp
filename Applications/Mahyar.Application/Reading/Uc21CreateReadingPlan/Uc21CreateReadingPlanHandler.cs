using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Mahyar.Application.Common;
using Mahyar.Application.QuranContent;
using Mahyar.Domain.Reading;
using Mahyar.Domain.Reading.Services;
using Mahyar.Domain.SharedKernel;

namespace Mahyar.Application.Reading.Uc21CreateReadingPlan
{
    /// <summary>UC-21 Create Reading Plan. Orchestration only; business rules stay in the Domain.</summary>
    public sealed class Uc21CreateReadingPlanHandler : ICommandHandler<Uc21CreateReadingPlanCommand, Uc21CreateReadingPlanResult>
    {
        private readonly IReadingPlanRepository _plans;
        private readonly IUnitOfWork _unitOfWork;
        private readonly ReadingScheduleService _scheduleService;
        private readonly IQuranReadQueries _quran;

        public Uc21CreateReadingPlanHandler(IReadingPlanRepository plans, IUnitOfWork unitOfWork, ReadingScheduleService scheduleService, IQuranReadQueries quran)
        {
            _plans = plans;
            _unitOfWork = unitOfWork;
            _scheduleService = scheduleService;
            _quran = quran;
        }

        public async Task<Uc21CreateReadingPlanResult> HandleAsync(Uc21CreateReadingPlanCommand command, CancellationToken cancellationToken)
        {
            // (a) build the value objects; invalid input fails here with no side effects
            var from = VerseReference.Create(command.FromSurah, command.FromVerse);
            var to = VerseReference.Create(command.ToSurah, command.ToVerse);
            var target = ReadingRange.Create(from, to);
            var frequency = ParseFrequency(command.Frequency);
            var goal = ReadingGoal.Create(target, frequency, command.Deadline);

            // F27: without the Quran text no range can be checked; say so instead of "invalid range"
            if ((await _quran.ListSurahsAsync(cancellationToken)).Count == 0)
                throw new ConflictException("content.quran_not_imported", "The Quran text has not been imported yet.");

            // (b) generate the schedule; this validates the target and must run before the plan is created
            var schedule = _scheduleService.Generate(goal, command.StartDate);

            // (c) create the plan
            var plan = ReadingPlan.Create(ReadingPlanId.New(), UserId.From(command.UserId), goal, command.StartDate);

            // (d) save the plan
            _plans.Add(plan);
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            return new Uc21CreateReadingPlanResult(plan.Id.Value, ToDtos(schedule));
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
