using Mahyar.Application.PersonalStudy;
using Mahyar.Domain.PersonalStudy;
using Mahyar.Domain.SharedKernel;
using Microsoft.EntityFrameworkCore;

namespace Mahyar.Persistence.PersonalStudy
{
    /// <summary>EF Core implementation of ICollectionRepository. Loads are tracked and include the bookmarks.</summary>
    public sealed class CollectionRepository : ICollectionRepository
    {
        private readonly MahyarDbContext _context;

        public CollectionRepository(MahyarDbContext context)
        {
            _context = context;
        }

        private IQueryable<Collection> WithBookmarks => _context.Set<Collection>().Include(c => c.Bookmarks);

        public Task<Collection?> GetByIdAsync(CollectionId id, CancellationToken cancellationToken) =>
            WithBookmarks.FirstOrDefaultAsync(c => c.Id == id, cancellationToken);

        public Task<Collection?> GetDefaultAsync(UserId userId, CancellationToken cancellationToken) =>
            WithBookmarks.FirstOrDefaultAsync(c => c.UserId == userId && c.IsDefault, cancellationToken);

        public Task<Collection?> FindByBookmarkAsync(UserId userId, BookmarkId bookmarkId, CancellationToken cancellationToken) =>
            WithBookmarks.FirstOrDefaultAsync(
                c => c.UserId == userId && c.Bookmarks.Any(b => b.Id == bookmarkId), cancellationToken);

        public Task<int> CountAsync(UserId userId, CancellationToken cancellationToken) =>
            _context.Set<Collection>().CountAsync(c => c.UserId == userId, cancellationToken);

        public void Add(Collection collection) => _context.Set<Collection>().Add(collection);
    }

    /// <summary>EF Core implementation of INoteRepository.</summary>
    public sealed class NoteRepository : INoteRepository
    {
        private readonly MahyarDbContext _context;

        public NoteRepository(MahyarDbContext context)
        {
            _context = context;
        }

        public Task<Note?> GetByIdAsync(NoteId id, CancellationToken cancellationToken) =>
            _context.Set<Note>().FirstOrDefaultAsync(n => n.Id == id, cancellationToken);

        public Task<int> CountAsync(UserId userId, CancellationToken cancellationToken) =>
            _context.Set<Note>().CountAsync(n => n.UserId == userId, cancellationToken);

        public void Add(Note note) => _context.Set<Note>().Add(note);
    }

    /// <summary>EF Core implementation of IHighlightRepository.</summary>
    public sealed class HighlightRepository : IHighlightRepository
    {
        private readonly MahyarDbContext _context;

        public HighlightRepository(MahyarDbContext context)
        {
            _context = context;
        }

        public Task<Highlight?> GetByIdAsync(HighlightId id, CancellationToken cancellationToken) =>
            _context.Set<Highlight>().FirstOrDefaultAsync(h => h.Id == id, cancellationToken);

        public Task<int> CountAsync(UserId userId, CancellationToken cancellationToken) =>
            _context.Set<Highlight>().CountAsync(h => h.UserId == userId, cancellationToken);

        public void Add(Highlight highlight) => _context.Set<Highlight>().Add(highlight);

        public void Remove(Highlight highlight) => _context.Set<Highlight>().Remove(highlight);
    }
}
