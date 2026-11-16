using System;
using Mahyar.Domain.PersonalStudy;
using Mahyar.Domain.PersonalStudy.Events;
using Mahyar.Domain.SharedKernel;
using Xunit;

namespace Mahyar.Domain.Tests.PersonalStudy
{
    public class NoteTests
    {
        private static readonly DateTime CreatedAt = new(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        private static readonly DateTime UpdatedAt = new(2026, 1, 2, 0, 0, 0, DateTimeKind.Utc);

        private static Note NewNote() =>
            Note.Create(
                NoteId.New(),
                UserId.New(),
                VerseReference.Create(1, 1),
                NoteContent.Create("Reflect on the opening."),
                CreatedAt);

        [Fact]
        public void Create_RaisesNoteCreated_AndStartsActive()
        {
            var noteId = NoteId.New();
            var userId = UserId.New();
            var verse = VerseReference.Create(2, 255);

            var note = Note.Create(noteId, userId, verse, NoteContent.Create("A note"), CreatedAt);

            Assert.Equal(userId, note.UserId);
            Assert.Equal(verse, note.Verse);
            Assert.Equal("A note", note.Content.Value);
            Assert.Equal(CreatedAt, note.CreatedAtUtc);
            Assert.Null(note.UpdatedAtUtc);
            Assert.False(note.IsDeleted);
            var evt = Assert.IsType<NoteCreated>(Assert.Single(note.DomainEvents));
            Assert.Equal(noteId, evt.NoteId);
            Assert.Equal(userId, evt.UserId);
            Assert.Equal(verse, evt.Verse);
        }

        [Fact]
        public void NoteContent_Create_TrimsValue()
        {
            Assert.Equal("Hello", NoteContent.Create("  Hello  ").Value);
        }

        [Fact]
        public void NoteContent_Create_EmptyOrTooLong_Throws()
        {
            Assert.Throws<ArgumentException>(() => NoteContent.Create(" "));
            Assert.Throws<ArgumentException>(() => NoteContent.Create(new string('a', 5001)));
        }

        [Fact]
        public void Update_ChangesContent_SetsUpdatedAt_AndRaisesNoteUpdated()
        {
            var note = NewNote();
            note.ClearDomainEvents();

            note.Update(NoteContent.Create("Revised."), UpdatedAt);

            Assert.Equal("Revised.", note.Content.Value);
            Assert.Equal(UpdatedAt, note.UpdatedAtUtc);
            var evt = Assert.IsType<NoteUpdated>(Assert.Single(note.DomainEvents));
            Assert.Equal(note.Id, evt.NoteId);
        }

        [Fact]
        public void Delete_MarksDeleted_AndRaisesNoteDeleted()
        {
            var note = NewNote();
            note.ClearDomainEvents();

            note.Delete();

            Assert.True(note.IsDeleted);
            var evt = Assert.IsType<NoteDeleted>(Assert.Single(note.DomainEvents));
            Assert.Equal(note.Id, evt.NoteId);
        }

        [Fact]
        public void Update_AfterDelete_Throws()
        {
            var note = NewNote();
            note.Delete();

            var ex = Assert.Throws<InvalidOperationException>(() =>
                note.Update(NoteContent.Create("Too late."), UpdatedAt));

            Assert.Equal("The note has been deleted.", ex.Message);
        }

        [Fact]
        public void Delete_AfterDelete_Throws()
        {
            var note = NewNote();
            note.Delete();

            var ex = Assert.Throws<InvalidOperationException>(() => note.Delete());

            Assert.Equal("The note has been deleted.", ex.Message);
        }
    }
}
