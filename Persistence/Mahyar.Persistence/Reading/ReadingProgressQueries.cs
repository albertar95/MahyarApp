using Mahyar.Application.Reading;
using Mahyar.Domain.Reading;
using Mahyar.Domain.SharedKernel;
using Microsoft.EntityFrameworkCore;

namespace Mahyar.Persistence.Reading
{
    /// <summary>
    /// Read-side implementation of IReadingProgressQueries for UC-25 (ADR-004 point 4): no-tracking projections.
    /// Value objects are unwrapped and plans are ordered in memory, so the query does not depend on how the
    /// provider orders converted values (same approach as QuranReadQueries).
    /// </summary>
    public sealed class ReadingProgressQueries : IReadingProgressQueries
    {
        private readonly MahyarDbContext _context;

        public ReadingProgressQueries(MahyarDbContext context)
        {
            _context = context;
        }

        public async Task<ReadingProgressDto?> GetAsync(UserId userId, ReadingPlanId? planId, CancellationToken cancellationToken)
        {
            // UC-25: a user sees only their own plans and sessions.
            var plans = _context.Set<ReadingPlan>()
                .AsNoTracking()
                .Where(plan => plan.UserId == userId);

            var completedSessions = _context.Set<ReadingSession>()
                .AsNoTracking()
                .Where(session => session.UserId == userId && session.Status == ReadingSessionStatus.Completed);

            if (planId is { } requestedPlanId)
            {
                plans = plans.Where(plan => plan.Id == requestedPlanId);
                completedSessions = completedSessions.Where(session =>
                    session.ReadingPlanId != null && session.ReadingPlanId.Value == requestedPlanId);
            }

            var rows = await plans
                .Select(plan => new
                {
                    plan.Id,
                    plan.Status,
                    plan.StartDate,
                    Percentage = plan.Progress.PercentageComplete,
                    CurrentSurah = (SurahNumber?)plan.Progress.CurrentPosition!.Surah,
                    CurrentVerse = (VerseNumber?)plan.Progress.CurrentPosition!.Verse,
                    FromSurah = plan.Goal.Target.From.Surah,
                    FromVerse = plan.Goal.Target.From.Verse,
                    ToSurah = plan.Goal.Target.To.Surah,
                    ToVerse = plan.Goal.Target.To.Verse,
                    plan.Goal.Deadline
                })
                .ToListAsync(cancellationToken);

            // null only when a plan id was given and no such plan belongs to the user
            if (planId is not null && rows.Count == 0)
            {
                return null;
            }

            var completedCount = await completedSessions.CountAsync(cancellationToken);

            var planDtos = rows
                .OrderBy(row => row.StartDate)
                .ThenBy(row => row.Id.Value)
                .Select(row => new PlanProgressDto(
                    row.Id.Value,
                    row.Status.ToString(),
                    row.Percentage,
                    row.CurrentSurah?.Value,
                    row.CurrentVerse?.Value,
                    row.FromSurah.Value,
                    row.FromVerse.Value,
                    row.ToSurah.Value,
                    row.ToVerse.Value,
                    row.StartDate,
                    row.Deadline))
                .ToList();

            return new ReadingProgressDto(planDtos, completedCount);
        }
    }
}
