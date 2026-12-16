using System;
using Mahyar.Domain.QuranContent;
using Mahyar.Domain.QuranContent.Events;
using Mahyar.Domain.SharedKernel;
using Xunit;

namespace Mahyar.Domain.Tests.QuranContent
{
    public class TranslationTests
    {
        private static readonly DateTime Now = new(2026, 12, 16, 0, 0, 0, DateTimeKind.Utc);
        private static readonly UserId Author = UserId.New();
        private static readonly UserId Reviewer = UserId.New();

        private static Translation Submitted(int verses = QuranTotals.Verses) =>
            Translation.Submit(
                TranslationId.New(), Language.Persian, " Persian ", "Rowad", "QuranEnc", "https://quranenc.com", "v1", verses, Author, Now);

        [Fact]
        public void Submit_StartsInReview_AndTrimsTexts()
        {
            var translation = Submitted();

            Assert.Equal(TranslationStatus.InReview, translation.Status);
            Assert.Equal("Persian", translation.Name);
            Assert.Equal(Author, translation.SubmittedBy);
            Assert.Empty(translation.DomainEvents);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(QuranTotals.Verses - 1)]
        [InlineData(QuranTotals.Verses + 1)]
        public void Submit_IncompleteTranslation_Throws(int verses) =>
            Assert.Throws<ArgumentException>(() => Submitted(verses));

        [Theory]
        [InlineData("")]
        [InlineData("   ")]
        public void Submit_EmptyName_Throws(string name) =>
            Assert.Throws<ArgumentException>(() => Translation.Submit(
                TranslationId.New(), Language.Persian, name, "p", "s", "u", "v", QuranTotals.Verses, Author, Now));

        [Fact]
        public void Approve_ByAnotherPerson_RecordsReview_AndRaisesContentApproved()
        {
            var translation = Submitted();

            translation.Approve(Reviewer, "  looks right ", Now);

            Assert.Equal(TranslationStatus.Approved, translation.Status);
            Assert.Equal(Reviewer, translation.ReviewedBy);
            Assert.Equal("looks right", translation.ReviewNotes);
            Assert.IsType<ContentApproved>(Assert.Single(translation.DomainEvents));
        }

        [Fact]
        public void Approve_BySubmitter_Throws() =>
            Assert.Throws<InvalidOperationException>(() => Submitted().Approve(Author, null, Now));

        [Fact]
        public void Reject_NeedsNotes_AndIsFinal()
        {
            var translation = Submitted();
            Assert.Throws<ArgumentException>(() => translation.Reject(Reviewer, " ", Now));

            translation.Reject(Reviewer, "typos in surah 2", Now);

            Assert.Equal(TranslationStatus.Rejected, translation.Status);
            Assert.IsType<ContentRejected>(Assert.Single(translation.DomainEvents));
            Assert.Throws<InvalidOperationException>(() => translation.Approve(Reviewer, null, Now));
            Assert.Throws<InvalidOperationException>(() => translation.Publish(Now));
        }

        [Fact]
        public void Publish_OnlyAfterApproval_AndRaisesTranslationPublished()
        {
            var translation = Submitted();
            Assert.Throws<InvalidOperationException>(() => translation.Publish(Now));

            translation.Approve(Reviewer, null, Now);
            translation.Publish(Now.AddDays(1));

            Assert.Equal(TranslationStatus.Published, translation.Status);
            Assert.Equal(Now.AddDays(1), translation.PublishedAtUtc);
            Assert.Contains(translation.DomainEvents, e => e is TranslationPublished { Language.Code: "fa" });
            Assert.Throws<InvalidOperationException>(() => translation.Publish(Now));
        }

        [Fact]
        public void Review_CannotBeRepeated()
        {
            var translation = Submitted();
            translation.Approve(Reviewer, null, Now);

            Assert.Throws<InvalidOperationException>(() => translation.Reject(UserId.New(), "no", Now));
        }
    }
}
