using Mahyar.Application.Identity.PersonalData;
using Mahyar.Domain.Reading;
using Mahyar.Domain.SharedKernel;
using Microsoft.EntityFrameworkCore;

namespace Mahyar.Persistence.Reading
{
    /// <summary>
    /// The Reading context's personal data: plans and sessions. Exported by UC-55 with verses referenced by number only,
    /// and hard-deleted by UC-56 (decision D46).
    /// </summary>
    public sealed class ReadingPersonalDataSection : IPersonalDataSection
    {
        private readonly MahyarDbContext _context;

        public ReadingPersonalDataSection(MahyarDbContext context)
        {
            _context = context;
        }

        public string Name => "reading";

        public async Task<object> CollectAsync(UserId userId, CancellationToken cancellationToken)
        {
            var plans = await _context.Set<ReadingPlan>()
                .AsNoTracking()
                .Where(plan => plan.UserId == userId)
                .ToListAsync(cancellationToken);
            var sessions = await _context.Set<ReadingSession>()
                .AsNoTracking()
                .Where(session => session.UserId == userId)
                .ToListAsync(cancellationToken);

            return new
            {
                Plans = plans.Select(plan => new
                {
                    Id = plan.Id.Value,
                    plan.StartDate,
                    Status = plan.Status.ToString(),
                    From = Verse(plan.Goal.Target.From),
                    To = Verse(plan.Goal.Target.To),
                    Frequency = plan.Goal.Frequency.ToString(),
                    plan.Goal.Deadline,
                    plan.Progress.PercentageComplete,
                    CurrentPosition = Verse(plan.Progress.CurrentPosition),
                }).ToList(),
                Sessions = sessions.Select(session => new
                {
                    Id = session.Id.Value,
                    PlanId = session.ReadingPlanId?.Value,
                    Status = session.Status.ToString(),
                    session.StartedAtUtc,
                    session.CompletedAtUtc,
                    LastPosition = Verse(session.LastPosition),
                }).ToList(),
            };
        }

        public async Task DeleteAsync(UserId userId, CancellationToken cancellationToken)
        {
            var sessions = await _context.Set<ReadingSession>()
                .Where(session => session.UserId == userId)
                .ToListAsync(cancellationToken);
            var plans = await _context.Set<ReadingPlan>()
                .Where(plan => plan.UserId == userId)
                .ToListAsync(cancellationToken);

            _context.RemoveRange(sessions);
            _context.RemoveRange(plans);
            await _context.SaveChangesAsync(cancellationToken);
        }

        private static object? Verse(VerseReference? reference) =>
            reference is null ? null : new { Surah = reference.Surah.Value, Verse = reference.Verse.Value };
    }
}
