using System;

namespace Mahyar.Application.Reading.Uc25ViewReadingProgress
{
    /// <summary>UC-25 View Reading Progress: input as received from the caller. PlanId is optional.</summary>
    public sealed record Uc25ViewReadingProgressQuery(Guid UserId, Guid? PlanId);
}
