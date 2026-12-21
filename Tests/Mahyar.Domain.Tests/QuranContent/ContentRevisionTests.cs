using System;
using System.Linq;
using Mahyar.Domain.QuranContent;
using Mahyar.Domain.QuranContent.Events;
using Mahyar.Domain.SharedKernel;
using Xunit;

namespace Mahyar.Domain.Tests.QuranContent
{
    public class ContentRevisionTests
    {
        private static readonly DateTime Now = new(2026, 12, 21, 0, 0, 0, DateTimeKind.Utc);
        private static readonly UserId Author = UserId.New();
        private static readonly UserId Reviewer = UserId.New();

        private static ContentRevision Submitted() =>
            ContentRevision.Submit(ContentRevisionId.New(), ContentKind.Translation, Guid.NewGuid(), " typo ", 2, Author, Now);

        [Fact]
        public void Submit_StartsInReview_RaisesEvent_AndIsActive()
        {
            var revision = Submitted();

            Assert.Equal(ContentRevisionStatus.InReview, revision.Status);
            Assert.Equal("typo", revision.Reason);
            Assert.True(revision.IsActive);
            Assert.IsType<ContentRevisionCreated>(Assert.Single(revision.DomainEvents));
        }

        [Theory]
        [InlineData("", 1)]
        [InlineData("  ", 1)]
        [InlineData("reason", 0)]
        public void Submit_InvalidInput_Throws(string reason, int changes) =>
            Assert.Throws<ArgumentException>(() =>
                ContentRevision.Submit(ContentRevisionId.New(), ContentKind.Tafsir, Guid.NewGuid(), reason, changes, Author, Now));

        [Fact]
        public void Submit_UnknownKindOrEmptyTarget_Throws()
        {
            Assert.Throws<ArgumentException>(() =>
                ContentRevision.Submit(ContentRevisionId.New(), (ContentKind)99, Guid.NewGuid(), "r", 1, Author, Now));
            Assert.Throws<ArgumentException>(() =>
                ContentRevision.Submit(ContentRevisionId.New(), ContentKind.Tafsir, Guid.Empty, "r", 1, Author, Now));
        }

        [Fact]
        public void Submitter_CannotReview() =>
            Assert.Throws<InvalidOperationException>(() => Submitted().Approve(Author, null, Now));

        [Fact]
        public void Reject_NeedsNotes_AndIsFinal()
        {
            var revision = Submitted();

            Assert.Throws<ArgumentException>(() => revision.Reject(Reviewer, " ", Now));
            revision.Reject(Reviewer, "no", Now);

            Assert.Equal(ContentRevisionStatus.Rejected, revision.Status);
            Assert.False(revision.IsActive);
            Assert.Throws<InvalidOperationException>(() => revision.Approve(Reviewer, null, Now));
            Assert.Throws<InvalidOperationException>(() => revision.Apply(Now));
        }

        [Fact]
        public void Apply_NeedsApproval_ThenFinishes()
        {
            var revision = Submitted();
            Assert.Throws<InvalidOperationException>(() => revision.Apply(Now));

            revision.Approve(Reviewer, "ok", Now);
            Assert.True(revision.IsActive);
            revision.Apply(Now.AddMinutes(1));

            Assert.Equal(ContentRevisionStatus.Applied, revision.Status);
            Assert.False(revision.IsActive);
            Assert.Equal(Now.AddMinutes(1), revision.AppliedAtUtc);
            Assert.Contains(revision.DomainEvents, e => e is ContentRevisionApplied);
            Assert.Throws<InvalidOperationException>(() => revision.Apply(Now));
        }

        [Fact]
        public void An_approved_revision_can_still_be_rejected_but_not_approved_twice()
        {
            var revision = Submitted();
            revision.Approve(Reviewer, null, Now);

            Assert.Throws<InvalidOperationException>(() => revision.Approve(UserId.New(), null, Now));
            revision.Reject(UserId.New(), "mistake", Now);

            Assert.Equal(ContentRevisionStatus.Rejected, revision.Status);
            Assert.False(revision.IsActive);
        }
    }
}
