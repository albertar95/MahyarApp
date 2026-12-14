using Mahyar.Application.PersonalStudy;
using Mahyar.Domain.PersonalStudy;
using Mahyar.Domain.SharedKernel;
using Microsoft.EntityFrameworkCore;

namespace Mahyar.Persistence.PersonalStudy
{
    /// <summary>EF Core implementation of IPersonalStudyQueries. Every query filters by the user.</summary>
    public sealed class PersonalStudyQueries : IPersonalStudyQueries
    {
        private readonly MahyarDbContext _context;

        public PersonalStudyQueries(MahyarDbContext context)
        {
            _context = context;
        }

        public async Task<IReadOnlyList<CollectionDto>> ListCollectionsAsync(UserId userId, CancellationToken cancellationToken)
        {
            var rows = await _context.Set<Collection>()
                .AsNoTracking()
                .Where(c => c.UserId == userId)
                .OrderByDescending(c => c.IsDefault)
                .ThenBy(c => c.CreatedAtUtc)
                .Select(c => new { c.Id, c.Name, c.IsDefault, c.CreatedAtUtc, Count = c.Bookmarks.Count() })
                .ToListAsync(cancellationToken);

            return rows.Select(r => new CollectionDto(r.Id.Value, r.Name.Value, r.IsDefault, r.CreatedAtUtc, r.Count)).ToList();
        }

        public async Task<IReadOnlyList<BookmarkDto>?> ListBookmarksAsync(
            UserId userId, CollectionId collectionId, int skip, int take, CancellationToken cancellationToken)
        {
            var owned = await _context.Set<Collection>()
                .AnyAsync(c => c.Id == collectionId && c.UserId == userId, cancellationToken);
            if (!owned)
                return null;

            var bookmarks = await _context.Set<Bookmark>()
                .AsNoTracking()
                .Where(b => EF.Property<CollectionId>(b, "CollectionId") == collectionId)
                .OrderBy(b => b.CreatedAtUtc)
                .ThenBy(b => b.Id)
                .Skip(skip)
                .Take(take)
                .ToListAsync(cancellationToken);

            return bookmarks
                .Select(b => new BookmarkDto(
                    b.Id.Value, collectionId.Value, b.Verse.Surah.Value, b.Verse.Verse.Value, b.CreatedAtUtc))
                .ToList();
        }

        public async Task<IReadOnlyList<NoteDto>> ListNotesAsync(
            UserId userId, int? surah, int? verse, int skip, int take, CancellationToken cancellationToken)
        {
            var query = _context.Set<Note>().AsNoTracking().Where(n => n.UserId == userId && !n.IsDeleted);
            if (surah is { } s)
            {
                var number = SurahNumber.Create(s);
                query = query.Where(n => n.Verse.Surah == number);
            }

            if (verse is { } v)
            {
                var number = VerseNumber.Create(v);
                query = query.Where(n => n.Verse.Verse == number);
            }

            var notes = await query
                .OrderBy(n => n.CreatedAtUtc)
                .ThenBy(n => n.Id)
                .Skip(skip)
                .Take(take)
                .ToListAsync(cancellationToken);

            return notes.Select(NoteDto.From).ToList();
        }

        public async Task<IReadOnlyList<HighlightDto>> ListHighlightsAsync(
            UserId userId, int? surah, int? verse, int skip, int take, CancellationToken cancellationToken)
        {
            var query = _context.Set<Highlight>().AsNoTracking().Where(h => h.UserId == userId);
            if (surah is { } s)
            {
                var number = SurahNumber.Create(s);
                query = query.Where(h => h.Verse.Surah == number);
            }

            if (verse is { } v)
            {
                var number = VerseNumber.Create(v);
                query = query.Where(h => h.Verse.Verse == number);
            }

            var highlights = await query
                .OrderBy(h => h.CreatedAtUtc)
                .ThenBy(h => h.Id)
                .Skip(skip)
                .Take(take)
                .ToListAsync(cancellationToken);

            return highlights.Select(HighlightDto.From).ToList();
        }
    }
}
