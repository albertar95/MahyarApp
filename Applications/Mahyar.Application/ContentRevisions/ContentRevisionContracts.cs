using Mahyar.Domain.QuranContent;

namespace Mahyar.Application.ContentRevisions
{
    /// <summary>One verse of a revision. OldText is what was published when the revision was made (audit).</summary>
    public sealed record ContentChangeDto(int Surah, int Verse, string? OldText, string NewText);

    public sealed record ContentRevisionDto(
        Guid Id, ContentKind Kind, Guid TargetId, string Reason, int ChangeCount, ContentRevisionStatus Status,
        Guid SubmittedBy, DateTime SubmittedAtUtc, Guid? ReviewedBy, DateTime? ReviewedAtUtc, string? ReviewNotes,
        DateTime? AppliedAtUtc)
    {
        public static ContentRevisionDto From(ContentRevision r) =>
            new(r.Id.Value, r.Kind, r.TargetId, r.Reason, r.ChangeCount, r.Status, r.SubmittedBy.Value,
                r.SubmittedAtUtc, r.ReviewedBy?.Value, r.ReviewedAtUtc, r.ReviewNotes, r.AppliedAtUtc);
    }

    public sealed record ContentRevisionDetailDto(ContentRevisionDto Revision, IReadOnlyList<ContentChangeDto> Changes);

    public sealed record ContentRevisionList(IReadOnlyList<ContentRevisionDto> Items);

    public interface IContentRevisionRepository
    {
        Task<ContentRevision?> GetByIdAsync(ContentRevisionId id, CancellationToken cancellationToken);

        /// <summary>True when a revision of this content is in review or approved but not applied yet.</summary>
        Task<bool> HasActiveAsync(ContentKind kind, Guid targetId, CancellationToken cancellationToken);

        void Add(ContentRevision revision);
    }

    /// <summary>The verse texts a revision reads and changes, and the saved changes of a revision.</summary>
    public interface IContentTexts
    {
        /// <summary>True when the translation or tafsir exists and is published.</summary>
        Task<bool> IsPublishedAsync(ContentKind kind, Guid targetId, CancellationToken cancellationToken);

        /// <summary>The published text of each verse that exists; verses without a text are left out.</summary>
        Task<IReadOnlyDictionary<(int Surah, int Verse), string>> GetTextsAsync(
            ContentKind kind, Guid targetId, IReadOnlyCollection<(int Surah, int Verse)> verses, CancellationToken cancellationToken);

        void AddChanges(ContentRevisionId revisionId, IReadOnlyList<ContentChangeDto> changes);

        Task<IReadOnlyList<ContentChangeDto>> GetChangesAsync(ContentRevisionId revisionId, CancellationToken cancellationToken);

        /// <summary>Writes the new texts over the published ones (saved with the unit of work).</summary>
        Task ReplaceTextsAsync(ContentKind kind, Guid targetId, IReadOnlyList<ContentChangeDto> changes, CancellationToken cancellationToken);
    }

    public interface IContentRevisionQueries
    {
        Task<IReadOnlyList<ContentRevisionDto>> ListAsync(ContentKind? kind, Guid? targetId, CancellationToken cancellationToken);
    }
}
