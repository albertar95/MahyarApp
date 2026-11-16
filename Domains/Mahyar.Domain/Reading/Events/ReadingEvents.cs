using Mahyar.Domain.Common;
using Mahyar.Domain.SharedKernel;

namespace Mahyar.Domain.Reading.Events
{
    // UC-21 Create Reading Plan
    public sealed record ReadingPlanCreated(ReadingPlanId ReadingPlanId, UserId UserId) : DomainEvent;

    // UC-22 Update Reading Plan
    public sealed record ReadingPlanUpdated(ReadingPlanId ReadingPlanId) : DomainEvent;

    // UC-22 Pause Reading Plan
    public sealed record ReadingPlanPaused(ReadingPlanId ReadingPlanId) : DomainEvent;

    // UC-22 Resume Reading Plan
    public sealed record ReadingPlanResumed(ReadingPlanId ReadingPlanId) : DomainEvent;

    // UC-22 Cancel Reading Plan
    public sealed record ReadingPlanCancelled(ReadingPlanId ReadingPlanId, UserId UserId) : DomainEvent;

    // Fired when a plan's target range has been fully read.
    public sealed record ReadingGoalCompleted(ReadingPlanId ReadingPlanId, UserId UserId) : DomainEvent;

    // UC-23 Start Reading Session
    public sealed record ReadingSessionStarted(ReadingSessionId ReadingSessionId, UserId UserId) : DomainEvent;

    public sealed record ReadingSessionPaused(ReadingSessionId ReadingSessionId) : DomainEvent;

    public sealed record ReadingSessionResumed(ReadingSessionId ReadingSessionId) : DomainEvent;

    // UC-24 Complete Reading Session
    public sealed record ReadingSessionCompleted(
        ReadingSessionId ReadingSessionId,
        UserId UserId,
        ReadingPlanId? ReadingPlanId,
        VerseReference LastPosition) : DomainEvent;

    // Raised by ReadingPlan.ApplyProgress when progress from a completed session is applied.
    public sealed record ReadingProgressUpdated(
        ReadingPlanId ReadingPlanId,
        ReadingProgress Progress) : DomainEvent;
}
