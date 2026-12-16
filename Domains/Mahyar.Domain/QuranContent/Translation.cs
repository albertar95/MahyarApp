using System;
using Mahyar.Domain.Common;
using Mahyar.Domain.QuranContent.Events;
using Mahyar.Domain.SharedKernel;

namespace Mahyar.Domain.QuranContent
{
    public readonly record struct TranslationId(Guid Value)
    {
        public static TranslationId New() => new(Guid.NewGuid());

        public static TranslationId From(Guid value)
        {
            if (value == Guid.Empty)
                throw new ArgumentException("TranslationId cannot be empty.", nameof(value));

            return new TranslationId(value);
        }

        public override string ToString() => Value.ToString();
    }

    /// <summary>
    /// UC-49/UC-51 — a translation of the whole Quran in one language. This aggregate holds what the licence asks to
    /// show (name, translator or publisher, source, version) and where the translation is in the review process.
    /// The verse texts are stored apart from it (there are thousands) and are never changed after the import.
    /// Process: InReview -> Approved (by a person other than the submitter) -> Published. A rejected translation
    /// is final; a corrected one is submitted again as a new translation.
    /// </summary>
    public sealed class Translation : AggregateRoot<TranslationId>
    {
        public const int MaxTextLength = 200;
        public const int MaxNotesLength = 2000;

        public Language Language { get; private set; }
        public string Name { get; private set; }
        public string Publisher { get; private set; }
        public string SourceName { get; private set; }
        public string SourceUrl { get; private set; }
        public string Version { get; private set; }
        public int VerseCount { get; private set; }
        public TranslationStatus Status { get; private set; }
        public UserId SubmittedBy { get; private set; }
        public DateTime SubmittedAtUtc { get; private set; }
        public UserId? ReviewedBy { get; private set; }
        public DateTime? ReviewedAtUtc { get; private set; }
        public string? ReviewNotes { get; private set; }
        public DateTime? PublishedAtUtc { get; private set; }

        // EF Core materialisation only.
        private Translation()
            : base(default)
        {
            Language = null!;
            Name = null!;
            Publisher = null!;
            SourceName = null!;
            SourceUrl = null!;
            Version = null!;
        }

        private Translation(
            TranslationId id, Language language, string name, string publisher, string sourceName, string sourceUrl,
            string version, int verseCount, UserId submittedBy, DateTime submittedAtUtc)
            : base(id)
        {
            Language = language;
            Name = name;
            Publisher = publisher;
            SourceName = sourceName;
            SourceUrl = sourceUrl;
            Version = version;
            VerseCount = verseCount;
            Status = TranslationStatus.InReview;
            SubmittedBy = submittedBy;
            SubmittedAtUtc = submittedAtUtc;
        }

        /// <summary>A translation that was imported and is now waiting for review.</summary>
        public static Translation Submit(
            TranslationId id, Language language, string name, string publisher, string sourceName, string sourceUrl,
            string version, int verseCount, UserId submittedBy, DateTime submittedAtUtc)
        {
            if (verseCount != QuranTotals.Verses)
                throw new ArgumentException(
                    $"A translation must cover all {QuranTotals.Verses} verses.", nameof(verseCount));

            return new Translation(
                id, language,
                Required(name, nameof(name)), Required(publisher, nameof(publisher)),
                Required(sourceName, nameof(sourceName)), Required(sourceUrl, nameof(sourceUrl)),
                Required(version, nameof(version)), verseCount, submittedBy, submittedAtUtc);
        }

        /// <summary>UC-51 — approve. The reviewer must be another person than the submitter.</summary>
        public void Approve(UserId reviewer, string? notes, DateTime reviewedAtUtc)
        {
            Review(reviewer, notes, reviewedAtUtc, TranslationStatus.Approved);

            RaiseDomainEvent(new ContentApproved(Id, reviewer));
        }

        /// <summary>UC-51 — reject. Notes are required so that the submitter knows why.</summary>
        public void Reject(UserId reviewer, string notes, DateTime reviewedAtUtc)
        {
            Required(notes, nameof(notes));
            Review(reviewer, notes, reviewedAtUtc, TranslationStatus.Rejected);

            RaiseDomainEvent(new ContentRejected(Id, reviewer));
        }

        /// <summary>UC-49 — publish. Only an approved translation can be published.</summary>
        public void Publish(DateTime publishedAtUtc)
        {
            if (Status != TranslationStatus.Approved)
                throw new InvalidOperationException("Only an approved translation can be published.");

            Status = TranslationStatus.Published;
            PublishedAtUtc = publishedAtUtc;

            RaiseDomainEvent(new TranslationPublished(Id, Language));
        }

        private void Review(UserId reviewer, string? notes, DateTime reviewedAtUtc, TranslationStatus result)
        {
            if (Status != TranslationStatus.InReview)
                throw new InvalidOperationException("Only a translation that is in review can be reviewed.");

            if (reviewer == SubmittedBy)
                throw new InvalidOperationException("A translation must be reviewed by someone other than its submitter.");

            if (notes is not null && notes.Trim().Length > MaxNotesLength)
                throw new ArgumentException($"Review notes can have at most {MaxNotesLength} characters.", nameof(notes));

            Status = result;
            ReviewedBy = reviewer;
            ReviewedAtUtc = reviewedAtUtc;
            ReviewNotes = string.IsNullOrWhiteSpace(notes) ? null : notes.Trim();
        }

        private static string Required(string value, string name)
        {
            if (string.IsNullOrWhiteSpace(value))
                throw new ArgumentException($"{name} cannot be empty.", name);

            value = value.Trim();
            if (value.Length > (name == "notes" ? MaxNotesLength : MaxTextLength))
                throw new ArgumentException($"{name} is too long.", name);

            return value;
        }
    }

    /// <summary>The size of the Quran, used to check that content is complete.</summary>
    public static class QuranTotals
    {
        public const int Surahs = 114;
        public const int Verses = 6236;
    }
}
