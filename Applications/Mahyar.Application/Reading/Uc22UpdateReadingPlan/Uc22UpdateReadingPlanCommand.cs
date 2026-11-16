using System;

namespace Mahyar.Application.Reading.Uc22UpdateReadingPlan
{
    /// <summary>UC-22 Update Reading Plan: input as received from the caller (raw values).</summary>
    public sealed record Uc22UpdateReadingPlanCommand(Guid UserId, Guid PlanId, int FromSurah, int FromVerse, int ToSurah, int ToVerse, string Frequency, DateOnly? Deadline);
}
