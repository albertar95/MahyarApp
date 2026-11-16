using System;
using System.Threading;
using System.Threading.Tasks;
using Mahyar.Application.Common;
using Mahyar.Domain.Reading;
using Mahyar.Domain.SharedKernel;

namespace Mahyar.Application.Reading.Uc23StartReadingSession
{
    /// <summary>UC-23 Start Reading Session. Orchestration only; business rules stay in the Domain.</summary>
    public sealed class Uc23StartReadingSessionHandler : ICommandHandler<Uc23StartReadingSessionCommand, Uc23StartReadingSessionResult>
    {
        private readonly IReadingSessionRepository _sessions;
        private readonly IReadingPlanRepository _plans;
        private readonly IUnitOfWork _unitOfWork;
        private readonly TimeProvider _timeProvider;

        public Uc23StartReadingSessionHandler(
            IReadingSessionRepository sessions,
            IReadingPlanRepository plans,
            IUnitOfWork unitOfWork,
            TimeProvider timeProvider)
        {
            _sessions = sessions;
            _plans = plans;
            _unitOfWork = unitOfWork;
            _timeProvider = timeProvider;
        }

        public async Task<Uc23StartReadingSessionResult> HandleAsync(Uc23StartReadingSessionCommand command, CancellationToken cancellationToken)
        {
            var userId = UserId.From(command.UserId);

            // (a) an optional plan must exist and belong to the caller; otherwise the same not-found answer
            ReadingPlanId? planId = null;
            if (command.PlanId is { } planGuid)
            {
                var id = ReadingPlanId.From(planGuid);
                var plan = await _plans.GetByIdAsync(id, cancellationToken);

                if (plan is null || plan.UserId != userId)
                    throw new NotFoundException("reading.plan_not_found", "The reading plan was not found.");

                planId = id;
            }

            // (b) start the session at the current UTC time
            var startedAtUtc = _timeProvider.GetUtcNow().UtcDateTime;
            var session = ReadingSession.Start(ReadingSessionId.New(), userId, planId, startedAtUtc);

            // (c) save the session
            _sessions.Add(session);
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            return new Uc23StartReadingSessionResult(session.Id.Value);
        }
    }
}
