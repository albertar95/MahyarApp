using System;
using Mahyar.Domain.Common;
using Mahyar.Domain.SharedKernel;

namespace Mahyar.Domain.PersonalStudy
{
    /// <summary>
    /// UC-12 — a saved verse. Child entity of the Collection aggregate: only Collection
    /// creates, removes and moves it, so its construction is internal to this assembly.
    /// </summary>
    public sealed class Bookmark : Entity<BookmarkId>
    {
        public VerseReference Verse { get; private set; }
        public DateTime CreatedAtUtc { get; private set; }

        // EF Core materialisation only.
        private Bookmark()
            : base(default)
        {
            Verse = null!;
        }

        internal Bookmark(BookmarkId id, VerseReference verse, DateTime createdAtUtc)
            : base(id)
        {
            Verse = verse;
            CreatedAtUtc = createdAtUtc;
        }
    }
}
