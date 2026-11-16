using System;
using System.Threading;
using System.Threading.Tasks;
using Mahyar.Application.Common;
using Mahyar.Domain.Reading;
using Mahyar.Domain.Reading.Services;
using Mahyar.Domain.SharedKernel;

namespace Mahyar.Application.Reading.Uc24CompleteReadingSession
{
    /// <summary>UC-24 Complete Reading Session. Orchestration only; business rules stay in the Domain.</summary>
    public sealed class Uc24CompleteReadingSessionHandler : ICommandHandler<Uc24CompleteReadingSessionCommand, Uc24CompleteReadingSessionResult>
    {
        private readonly IReadingSessionRepository _sessions;
        private readonly IReadingPlanRepository _plans;
        private readonly IUnitOfWork _unitOfWork;
        private readonly ReadingProgressCalculator _calculator;
        private readonly TimeProvider _timeProvider;

        public Uc24CompleteReadingSessionHandler(
            IReadingSessionRepository sessions,
            IReadingPlanRepository plans,
            IUnitOfWork unitOfWork,
            ReadingProgressCalculator calculator,
            TimeProvider timeProvider)
        {
            _sessions = sessions;
            _plans = plans;
            _unitOfWork = unitOfWork;
            _calculator = calculator;
            _timeProvider = timeProvider;
        }

        public async Task<Uc24CompleteReadingSessionResult> HandleAsync(Uc24CompleteReadingSessionCommand command, CancellationToken cancellationToken)
        {
            var userId = UserId.From(command.UserId);

            // (a) load the session; a missing session and another user's session get the same answer
            var session = await _sessions.GetByIdAsync(ReadingSessionId.From(command.SessionId), cancellationToken);

            if (session is null || session.UserId != userId)
                throw new NotFoundException("reading.session_not_found", "The reading session was not found.");

            // (b) complete the session; completing it twice raises InvalidOperationException
            var position = VerseReference.Create(command.Surah, command.Verse);
            session.Complete(position, _timeProvider.GetUtcNow().UtcDateTime);

            // (c) update the linked plan's progress, unless the plan is finished or cancelled (decision F33)
            double? percentage = null;
            if (session.ReadingPlanId is { } planId)
            {
                var plan = await _plans.GetByIdAsync(planId, cancellationToken);

                if (plan is not null
                    && plan.UserId == userId
                    && plan.Status is not (ReadingPlanStatus.Completed or ReadingPlanStatus.Cancelled))
                {
                    var progress = _calculator.Calculate(plan.Goal, position);
                    plan.ApplyProgress(progress);
                    percentage = progress.PercentageComplete;
                }
            }

            // (d) save once, for the session and the plan together
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            return new Uc24CompleteReadingSessionResult(session.Id.Value, percentage);
        }
    }
}
