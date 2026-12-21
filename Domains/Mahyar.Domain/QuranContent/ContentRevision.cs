using System;
using Mahyar.Domain.Common;
using Mahyar.Domain.QuranContent.Events;
using Mahyar.Domain.SharedKernel;

namespace Mahyar.Domain.QuranContent
{
    public readonly record struct ContentRevisionId(Guid Value)
    {
        public static ContentRevisionId New() => new(Guid.NewGuid());

        public static ContentRevisionId From(Guid value)
        {
            if (value == Guid.Empty)
                throw new ArgumentException("ContentRevisionId cannot be empty.", nameof(value));

            return new ContentRevisionId(value);
        }

        public override string ToString() => Value.ToString();
    }

    /// <summary>What a revision corrects. Arabic text corrections are not part of UC-52 yet.</summary>
    public enum ContentKind
    {
        Translation = 1,
        Tafsir = 2,
    }

    public enum ContentRevisionStatus
    {
        InReview = 1,
        Approved = 2,
        Rejected = 3,
        Applied = 4,
    }

    /// <summary>
    /// UC-52 — a correction of verse texts of a published translation or tafsir. The old and new texts of every
    /// changed verse are kept apart (audit). Process: InReview -> Approved (by someone other than the submitter,
    /// OD5) -> Applied. A rejected revision is final.
    /// </summary>
    public sealed class ContentRevision : AggregateRoot<ContentRevisionId>
    {
        public const int MaxReasonLength = 2000;
        public const int MaxNotesLength = 2000;

        public ContentKind Kind { get; private set; }
        public Guid TargetId { get; private set; }
        public string Reason { get; private set; }
        public int ChangeCount { get; private set; }
        public ContentRevisionStatus Status { get; private set; }
        public UserId SubmittedBy { get; private set; }
        public DateTime SubmittedAtUtc { get; private set; }
        public UserId? ReviewedBy { get; private set; }
        public DateTime? ReviewedAtUtc { get; private set; }
        public string? ReviewNotes { get; private set; }
        public DateTime? AppliedAtUtc { get; private set; }

        // EF Core materialisation only.
        private ContentRevision()
            : base(default)
        {
            Reason = null!;
        }

        private ContentRevision(
            ContentRevisionId id, ContentKind kind, Guid targetId, string reason, int changeCount,
            UserId submittedBy, DateTime submittedAtUtc)
            : base(id)
        {
            Kind = kind;
            TargetId = targetId;
            Reason = reason;
            ChangeCount = changeCount;
            Status = ContentRevisionStatus.InReview;
            SubmittedBy = submittedBy;
            SubmittedAtUtc = submittedAtUtc;
        }

        public static ContentRevision Submit(
            ContentRevisionId id, ContentKind kind, Guid targetId, string reason, int changeCount,
            UserId submittedBy, DateTime submittedAtUtc)
        {
            if (!Enum.IsDefined(kind))
                throw new ArgumentException("Unknown content kind.", nameof(kind));

            if (targetId == Guid.Empty)
                throw new ArgumentException("The content cannot be empty.", nameof(targetId));

            if (string.IsNullOrWhiteSpace(reason) || reason.Trim().Length > MaxReasonLength)
                throw new ArgumentException("A reason is required.", nameof(reason));

            if (changeCount < 1)
                throw new ArgumentException("A revision must change at least one verse.", nameof(changeCount));

            var revision = new ContentRevision(id, kind, targetId, reason.Trim(), changeCount, submittedBy, submittedAtUtc);
            revision.RaiseDomainEvent(new ContentRevisionCreated(id, kind, targetId));

            return revision;
        }

        /// <summary>True while the revision blocks another one on the same content.</summary>
        public bool IsActive => Status == ContentRevisionStatus.InReview || Status == ContentRevisionStatus.Approved;

        public void Approve(UserId reviewer, string? notes, DateTime reviewedAtUtc) =>
            Review(reviewer, notes, reviewedAtUtc, ContentRevisionStatus.Approved);

        public void Reject(UserId reviewer, string notes, DateTime reviewedAtUtc)
        {
            if (string.IsNullOrWhiteSpace(notes))
                throw new ArgumentException("Notes are required.", nameof(notes));

            Review(reviewer, notes, reviewedAtUtc, ContentRevisionStatus.Rejected);
        }

        /// <summary>The new texts become the published texts. Only an approved revision can be applied.</summary>
        public void Apply(DateTime appliedAtUtc)
        {
            if (Status != ContentRevisionStatus.Approved)
                throw new InvalidOperationException("Only an approved revision can be applied.");

            Status = ContentRevisionStatus.Applied;
            AppliedAtUtc = appliedAtUtc;

            RaiseDomainEvent(new ContentRevisionApplied(Id, Kind, TargetId));
        }

        private void Review(UserId reviewer, string? notes, DateTime reviewedAtUtc, ContentRevisionStatus result)
        {
            // an approved revision can still be rejected (a mistaken approval), but not approved again
            var canReview = Status == ContentRevisionStatus.InReview
                || (Status == ContentRevisionStatus.Approved && result == ContentRevisionStatus.Rejected);
            if (!canReview)
                throw new InvalidOperationException("Only a revision that is in review can be reviewed.");

            if (reviewer == SubmittedBy)
                throw new InvalidOperationException("A revision must be reviewed by someone other than its submitter.");

            if (notes is not null && notes.Trim().Length > MaxNotesLength)
                throw new ArgumentException($"Review notes can have at most {MaxNotesLength} characters.", nameof(notes));

            Status = result;
            ReviewedBy = reviewer;
            ReviewedAtUtc = reviewedAtUtc;
            ReviewNotes = string.IsNullOrWhiteSpace(notes) ? null : notes.Trim();
        }
    }
}
