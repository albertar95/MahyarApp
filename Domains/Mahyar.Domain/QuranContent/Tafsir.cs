using System;
using Mahyar.Domain.Common;
using Mahyar.Domain.QuranContent.Events;
using Mahyar.Domain.SharedKernel;

namespace Mahyar.Domain.QuranContent
{
    public readonly record struct TafsirId(Guid Value)
    {
        public static TafsirId New() => new(Guid.NewGuid());

        public static TafsirId From(Guid value)
        {
            if (value == Guid.Empty)
                throw new ArgumentException("TafsirId cannot be empty.", nameof(value));

            return new TafsirId(value);
        }

        public override string ToString() => Value.ToString();
    }

    /// <summary>
    /// UC-50/UC-51 — a tafsir in one language. This aggregate holds what the licence asks to
    /// show (name, translator or author, source, version) and where the tafsir is in the review process.
    /// The verse texts are stored apart from it (there are thousands) and are never changed after the import.
    /// Process: InReview -> Approved (by a person other than the submitter) -> Published. A rejected tafsir
    /// is final; a corrected one is submitted again as a new tafsir.
    /// </summary>
    public sealed class Tafsir : AggregateRoot<TafsirId>
    {
        public const int MaxTextLength = 200;
        public const int MaxNotesLength = 2000;

        public Language Language { get; private set; }
        public string Name { get; private set; }
        public string Author { get; private set; }
        public string SourceName { get; private set; }
        public string SourceUrl { get; private set; }
        public string Version { get; private set; }
        public int EntryCount { get; private set; }
        public TafsirStatus Status { get; private set; }
        public UserId SubmittedBy { get; private set; }
        public DateTime SubmittedAtUtc { get; private set; }
        public UserId? ReviewedBy { get; private set; }
        public DateTime? ReviewedAtUtc { get; private set; }
        public string? ReviewNotes { get; private set; }
        public DateTime? PublishedAtUtc { get; private set; }

        // EF Core materialisation only.
        private Tafsir()
            : base(default)
        {
            Language = null!;
            Name = null!;
            Author = null!;
            SourceName = null!;
            SourceUrl = null!;
            Version = null!;
        }

        private Tafsir(
            TafsirId id, Language language, string name, string author, string sourceName, string sourceUrl,
            string version, int entryCount, UserId submittedBy, DateTime submittedAtUtc)
            : base(id)
        {
            Language = language;
            Name = name;
            Author = author;
            SourceName = sourceName;
            SourceUrl = sourceUrl;
            Version = version;
            EntryCount = entryCount;
            Status = TafsirStatus.InReview;
            SubmittedBy = submittedBy;
            SubmittedAtUtc = submittedAtUtc;
        }

        /// <summary>A tafsir that was imported and is now waiting for review.</summary>
        public static Tafsir Submit(
            TafsirId id, Language language, string name, string author, string sourceName, string sourceUrl,
            string version, int entryCount, UserId submittedBy, DateTime submittedAtUtc)
        {
            if (entryCount < 1)
                throw new ArgumentException("A tafsir must have verses.", nameof(entryCount));

            return new Tafsir(
                id, language,
                Required(name, nameof(name)), Required(author, nameof(author)),
                Required(sourceName, nameof(sourceName)), Required(sourceUrl, nameof(sourceUrl)),
                Required(version, nameof(version)), entryCount, submittedBy, submittedAtUtc);
        }

        /// <summary>UC-51 — approve. The reviewer must be another person than the submitter.</summary>
        public void Approve(UserId reviewer, string? notes, DateTime reviewedAtUtc)
        {
            Review(reviewer, notes, reviewedAtUtc, TafsirStatus.Approved);

            RaiseDomainEvent(new TafsirApproved(Id, reviewer));
        }

        /// <summary>UC-51 — reject. Notes are required so that the submitter knows why.</summary>
        public void Reject(UserId reviewer, string notes, DateTime reviewedAtUtc)
        {
            Required(notes, nameof(notes));
            Review(reviewer, notes, reviewedAtUtc, TafsirStatus.Rejected);

            RaiseDomainEvent(new TafsirRejected(Id, reviewer));
        }

        /// <summary>UC-50 — publish. Only an approved tafsir can be published.</summary>
        public void Publish(DateTime publishedAtUtc)
        {
            if (Status != TafsirStatus.Approved)
                throw new InvalidOperationException("Only an approved tafsir can be published.");

            Status = TafsirStatus.Published;
            PublishedAtUtc = publishedAtUtc;

            RaiseDomainEvent(new TafsirPublished(Id, Language));
        }

        private void Review(UserId reviewer, string? notes, DateTime reviewedAtUtc, TafsirStatus result)
        {
            if (Status != TafsirStatus.InReview)
                throw new InvalidOperationException("Only a tafsir that is in review can be reviewed.");

            if (reviewer == SubmittedBy)
                throw new InvalidOperationException("A tafsir must be reviewed by someone other than its submitter.");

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

    }
