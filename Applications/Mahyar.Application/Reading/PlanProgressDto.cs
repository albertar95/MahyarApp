using System;

namespace Mahyar.Application.Reading
{
    /// <summary>Progress of one reading plan, as read by UC-25 View Reading Progress.</summary>
    public sealed record PlanProgressDto(Guid PlanId, string Status, double Percentage, int? CurrentSurah, int? CurrentVerse, int FromSurah, int FromVerse, int ToSurah, int ToVerse, DateOnly StartDate, DateOnly? Deadline);
}
