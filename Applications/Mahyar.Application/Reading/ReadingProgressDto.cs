using System.Collections.Generic;

namespace Mahyar.Application.Reading
{
    /// <summary>Read model for UC-25 View Reading Progress: the user's plans and their completed session count.</summary>
    public sealed record ReadingProgressDto(IReadOnlyList<PlanProgressDto> Plans, int CompletedSessions);
}
