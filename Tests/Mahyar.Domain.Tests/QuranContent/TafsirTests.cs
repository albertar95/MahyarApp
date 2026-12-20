using System;
using Mahyar.Domain.QuranContent;
using Mahyar.Domain.QuranContent.Events;
using Mahyar.Domain.SharedKernel;
using Xunit;

namespace Mahyar.Domain.Tests.QuranContent
{
    public class TafsirTests
    {
        private static readonly DateTime Now = new(2026, 12, 16, 0, 0, 0, DateTimeKind.Utc);
        private static readonly UserId Author = UserId.New();
        private static readonly UserId Reviewer = UserId.New();

        private static Tafsir Submitted(int verses = 6236) =>
            Tafsir.Submit(
                TafsirId.New(), Language.Persian, " Persian ", "Rowad", "QuranEnc", "https://quranenc.com", "v1", verses, Author, Now);

        [Fact]
        public void Submit_StartsInReview_AndTrimsTexts()
        {
            var tafsir = Submitted();

            Assert.Equal(TafsirStatus.InReview, tafsir.Status);
            Assert.Equal("Persian", tafsir.Name);
            Assert.Equal(Author, tafsir.SubmittedBy);
            Assert.Empty(tafsir.DomainEvents);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-1)]
        public void Submit_WithoutVerses_Throws(int verses) =>
            Assert.Throws<ArgumentException>(() => Submitted(verses));

        [Theory]
        [InlineData("")]
        [InlineData("   ")]
        public void Submit_EmptyName_Throws(string name) =>
            Assert.Throws<ArgumentException>(() => Tafsir.Submit(
                TafsirId.New(), Language.Persian, name, "p", "s", "u", "v", 6236, Author, Now));

        [Fact]
        public void Approve_ByAnotherPerson_RecordsReview_AndRaisesTafsirApproved()
        {
            var tafsir = Submitted();

            tafsir.Approve(Reviewer, "  looks right ", Now);

            Assert.Equal(TafsirStatus.Approved, tafsir.Status);
            Assert.Equal(Reviewer, tafsir.ReviewedBy);
            Assert.Equal("looks right", tafsir.ReviewNotes);
            Assert.IsType<TafsirApproved>(Assert.Single(tafsir.DomainEvents));
        }

        [Fact]
        public void Approve_BySubmitter_Throws() =>
            Assert.Throws<InvalidOperationException>(() => Submitted().Approve(Author, null, Now));

        [Fact]
        public void Reject_NeedsNotes_AndIsFinal()
        {
            var tafsir = Submitted();
            Assert.Throws<ArgumentException>(() => tafsir.Reject(Reviewer, " ", Now));

            tafsir.Reject(Reviewer, "typos in surah 2", Now);

            Assert.Equal(TafsirStatus.Rejected, tafsir.Status);
            Assert.IsType<TafsirRejected>(Assert.Single(tafsir.DomainEvents));
            Assert.Throws<InvalidOperationException>(() => tafsir.Approve(Reviewer, null, Now));
            Assert.Throws<InvalidOperationException>(() => tafsir.Publish(Now));
        }

        [Fact]
        public void Publish_OnlyAfterApproval_AndRaisesTafsirPublished()
        {
            var tafsir = Submitted();
            Assert.Throws<InvalidOperationException>(() => tafsir.Publish(Now));

            tafsir.Approve(Reviewer, null, Now);
            tafsir.Publish(Now.AddDays(1));

            Assert.Equal(TafsirStatus.Published, tafsir.Status);
            Assert.Equal(Now.AddDays(1), tafsir.PublishedAtUtc);
            Assert.Contains(tafsir.DomainEvents, e => e is TafsirPublished { Language.Code: "fa" });
            Assert.Throws<InvalidOperationException>(() => tafsir.Publish(Now));
        }

        [Fact]
        public void Review_CannotBeRepeated()
        {
            var tafsir = Submitted();
            tafsir.Approve(Reviewer, null, Now);

            Assert.Throws<InvalidOperationException>(() => tafsir.Reject(UserId.New(), "no", Now));
        }
    }
}
