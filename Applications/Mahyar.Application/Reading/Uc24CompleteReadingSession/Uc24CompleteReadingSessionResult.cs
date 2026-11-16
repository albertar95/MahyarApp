using System;

namespace Mahyar.Application.Reading.Uc24CompleteReadingSession
{
    /// <summary>UC-24 Complete Reading Session: the session id, and the linked plan's percentage (null when there is no plan or the plan was skipped).</summary>
    public sealed record Uc24CompleteReadingSessionResult(Guid SessionId, double? PlanPercentage);
}
