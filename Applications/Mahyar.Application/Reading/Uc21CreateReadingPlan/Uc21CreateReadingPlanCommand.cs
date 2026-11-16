using System;

namespace Mahyar.Application.Reading.Uc21CreateReadingPlan
{
    /// <summary>UC-21 Create Reading Plan: input as received from the caller (raw values).</summary>
    public sealed record Uc21CreateReadingPlanCommand(Guid UserId, int FromSurah, int FromVerse, int ToSurah, int ToVerse, string Frequency, DateOnly StartDate, DateOnly? Deadline);
}
