using Mahyar.Application.PersonalStudy;
using Mahyar.Domain.PersonalStudy;
using Mahyar.Domain.SharedKernel;

namespace Mahyar.Application.Tests.PersonalStudy
{
    internal sealed class FakeCollectionRepository : ICollectionRepository
    {
        public List<Collection> Items { get; } = new();

        public Task<Collection?> GetByIdAsync(CollectionId id, CancellationToken cancellationToken) =>
            Task.FromResult(Items.FirstOrDefault(c => c.Id == id));

        public Task<Collection?> GetDefaultAsync(UserId userId, CancellationToken cancellationToken) =>
            Task.FromResult(Items.FirstOrDefault(c => c.UserId == userId && c.IsDefault));

        public Task<Collection?> FindByBookmarkAsync(UserId userId, BookmarkId bookmarkId, CancellationToken cancellationToken) =>
            Task.FromResult(Items.FirstOrDefault(c => c.UserId == userId && c.Bookmarks.Any(b => b.Id == bookmarkId)));

        public Task<int> CountAsync(UserId userId, CancellationToken cancellationToken) =>
            Task.FromResult(Items.Count(c => c.UserId == userId));

        public void Add(Collection collection) => Items.Add(collection);
    }

    internal sealed class FakeNoteRepository : INoteRepository
    {
        public List<Note> Items { get; } = new();

        public Task<Note?> GetByIdAsync(NoteId id, CancellationToken cancellationToken) =>
            Task.FromResult(Items.FirstOrDefault(n => n.Id == id));

        public Task<int> CountAsync(UserId userId, CancellationToken cancellationToken) =>
            Task.FromResult(Items.Count(n => n.UserId == userId));

        public void Add(Note note) => Items.Add(note);
    }

    internal sealed class FakeHighlightRepository : IHighlightRepository
    {
        public List<Highlight> Items { get; } = new();

        public Task<Highlight?> GetByIdAsync(HighlightId id, CancellationToken cancellationToken) =>
            Task.FromResult(Items.FirstOrDefault(h => h.Id == id));

        public Task<int> CountAsync(UserId userId, CancellationToken cancellationToken) =>
            Task.FromResult(Items.Count(h => h.UserId == userId));

        public void Add(Highlight highlight) => Items.Add(highlight);

        public void Remove(Highlight highlight) => Items.Remove(highlight);
    }
}
