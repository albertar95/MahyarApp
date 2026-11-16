using System;

namespace Mahyar.Application.Reading.Uc23StartReadingSession
{
    /// <summary>UC-23 Start Reading Session: input as received from the caller (raw values).</summary>
    public sealed record Uc23StartReadingSessionCommand(Guid UserId, Guid? PlanId);
}
