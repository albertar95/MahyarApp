using System;
using System.Collections.Generic;

namespace Mahyar.Application.Reading.Uc21CreateReadingPlan
{
    /// <summary>UC-21 Create Reading Plan: the new plan's id and the schedule generated for it.</summary>
    public sealed record Uc21CreateReadingPlanResult(Guid PlanId, IReadOnlyList<ScheduledReadingDto> Schedule);
}
