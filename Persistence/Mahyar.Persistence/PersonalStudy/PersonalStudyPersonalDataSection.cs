using Mahyar.Application.Identity.PersonalData;
using Mahyar.Domain.PersonalStudy;
using Mahyar.Domain.SharedKernel;
using Microsoft.EntityFrameworkCore;

namespace Mahyar.Persistence.PersonalStudy
{
    /// <summary>
    /// The Personal Study context's personal data: exported by UC-55 and hard-deleted by UC-56. Deleted notes are
    /// still stored, so they are exported too, marked as deleted.
    /// </summary>
    public sealed class PersonalStudyPersonalDataSection : IPersonalDataSection
    {
        private readonly MahyarDbContext _context;

        public PersonalStudyPersonalDataSection(MahyarDbContext context)
        {
            _context = context;
        }

        public string Name => "study";

        public async Task<object> CollectAsync(UserId userId, CancellationToken cancellationToken)
        {
            var collections = await _context.Set<Collection>()
                .AsNoTracking()
                .Include(c => c.Bookmarks)
                .Where(c => c.UserId == userId)
                .ToListAsync(cancellationToken);
            var notes = await _context.Set<Note>()
                .AsNoTracking()
                .Where(n => n.UserId == userId)
                .ToListAsync(cancellationToken);
            var highlights = await _context.Set<Highlight>()
                .AsNoTracking()
                .Where(h => h.UserId == userId)
                .ToListAsync(cancellationToken);

            return new
            {
                Collections = collections.Select(c => new
                {
                    Id = c.Id.Value,
                    Name = c.Name.Value,
                    c.IsDefault,
                    c.CreatedAtUtc,
                    Bookmarks = c.Bookmarks.Select(b => new
                    {
                        Id = b.Id.Value,
                        Surah = b.Verse.Surah.Value,
                        Verse = b.Verse.Verse.Value,
                        b.CreatedAtUtc,
                    }).ToList(),
                }).ToList(),
                Notes = notes.Select(n => new
                {
                    Id = n.Id.Value,
                    Surah = n.Verse.Surah.Value,
                    Verse = n.Verse.Verse.Value,
                    Content = n.Content.Value,
                    n.CreatedAtUtc,
                    n.UpdatedAtUtc,
                    n.IsDeleted,
                }).ToList(),
                Highlights = highlights.Select(h => new
                {
                    Id = h.Id.Value,
                    Surah = h.Verse.Surah.Value,
                    Verse = h.Verse.Verse.Value,
                    h.StartOffset,
                    h.EndOffset,
                    Color = h.Color.ToString(),
                    h.CreatedAtUtc,
                }).ToList(),
            };
        }

        public async Task DeleteAsync(UserId userId, CancellationToken cancellationToken)
        {
            // bookmarks go with their collection (cascade in the database)
            await _context.Set<Collection>().Where(c => c.UserId == userId).ExecuteDeleteAsync(cancellationToken);
            await _context.Set<Note>().Where(n => n.UserId == userId).ExecuteDeleteAsync(cancellationToken);
            await _context.Set<Highlight>().Where(h => h.UserId == userId).ExecuteDeleteAsync(cancellationToken);
        }
    }
}
