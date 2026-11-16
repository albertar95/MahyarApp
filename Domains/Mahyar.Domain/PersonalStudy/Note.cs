using System;
using Mahyar.Domain.Common;
using Mahyar.Domain.PersonalStudy.Events;
using Mahyar.Domain.SharedKernel;

namespace Mahyar.Domain.PersonalStudy
{
    /// <summary>
    /// UC-16/UC-17/UC-18 — a personal note attached to a verse. A deleted note is kept
    /// as a tombstone (IsDeleted) and can no longer be changed.
    /// </summary>
    public sealed class Note : AggregateRoot<NoteId>
    {
        public UserId UserId { get; private set; }
        public VerseReference Verse { get; private set; }
        public NoteContent Content { get; private set; }
        public DateTime CreatedAtUtc { get; private set; }
        public DateTime? UpdatedAtUtc { get; private set; }
        public bool IsDeleted { get; private set; }

        // EF Core materialisation only.
        private Note()
            : base(default)
        {
            Verse = null!;
            Content = null!;
        }

        private Note(
            NoteId id,
            UserId userId,
            VerseReference verse,
            NoteContent content,
            DateTime createdAtUtc)
            : base(id)
        {
            UserId = userId;
            Verse = verse;
            Content = content;
            CreatedAtUtc = createdAtUtc;
        }

        /// <summary>UC-16 — Add Note to Verse.</summary>
        public static Note Create(
            NoteId id,
            UserId userId,
            VerseReference verse,
            NoteContent content,
            DateTime createdAtUtc)
        {
            var note = new Note(id, userId, verse, content, createdAtUtc);

            note.RaiseDomainEvent(new NoteCreated(id, userId, verse));

            return note;
        }

        /// <summary>UC-17 — Update Note. A deleted note cannot be updated.</summary>
        public void Update(NoteContent content, DateTime updatedAtUtc)
        {
            EnsureNotDeleted();

            Content = content;
            UpdatedAtUtc = updatedAtUtc;

            RaiseDomainEvent(new NoteUpdated(Id));
        }

        /// <summary>UC-18 — Delete Note. A note can be deleted only once.</summary>
        public void Delete()
        {
            EnsureNotDeleted();

            IsDeleted = true;

            RaiseDomainEvent(new NoteDeleted(Id));
        }

        private void EnsureNotDeleted()
        {
            if (IsDeleted)
                throw new InvalidOperationException("The note has been deleted.");
        }
    }
}
