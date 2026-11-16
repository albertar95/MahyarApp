using System;
using System.Collections.Generic;

namespace Mahyar.Application.Reading.Uc22UpdateReadingPlan
{
    /// <summary>UC-22 Update Reading Plan: the plan's id and the recalculated schedule.</summary>
    public sealed record Uc22UpdateReadingPlanResult(Guid PlanId, IReadOnlyList<ScheduledReadingDto> Schedule);
}
