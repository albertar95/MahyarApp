using Mahyar.Application.Common;
using Mahyar.Domain.QuranContent;
using Mahyar.Domain.SharedKernel;

namespace Mahyar.Application.ContentRevisions
{
    public sealed record Uc52CreateRevisionCommand(
        Guid SubmittedBy, ContentKind Kind, Guid TargetId, string Reason, IReadOnlyList<ContentChangeDto> Changes);

    /// <summary>
    /// UC-52 Update Content. Corrects verse texts of a published translation or tafsir: the changes are kept as a
    /// revision with the old and new text, reviewed by a second person (UC-51 rules) and only then applied.
    /// </summary>
    public sealed class Uc52CreateRevisionHandler : ICommandHandler<Uc52CreateRevisionCommand, ContentRevisionDetailDto>
    {
        public const int MaxChanges = 500;
        public const int MaxTextLength = 100_000;

        private readonly IContentRevisionRepository _revisions;
        private readonly IContentTexts _texts;
        private readonly IUnitOfWork _unitOfWork;
        private readonly TimeProvider _timeProvider;

        public Uc52CreateRevisionHandler(
            IContentRevisionRepository revisions, IContentTexts texts, IUnitOfWork unitOfWork, TimeProvider timeProvider)
        {
            _revisions = revisions;
            _texts = texts;
            _unitOfWork = unitOfWork;
            _timeProvider = timeProvider;
        }

        public async Task<ContentRevisionDetailDto> HandleAsync(Uc52CreateRevisionCommand command, CancellationToken cancellationToken)
        {
            if (command.Changes is null || command.Changes.Count == 0 || command.Changes.Any(c => c is null))
                throw new ValidationException("revision.no_changes", "A revision needs at least one changed verse.");

            if (command.Changes.Count > MaxChanges)
                throw new ValidationException("revision.too_many_changes", $"A revision can change at most {MaxChanges} verses.");

            if (!Enum.IsDefined(command.Kind))
                throw new ValidationException("revision.invalid_kind", "The kind of content is not known.");

            var seen = new HashSet<(int, int)>();
            foreach (var change in command.Changes)
            {
                VerseReference.Create(change.Surah, change.Verse);

                if (!seen.Add((change.Surah, change.Verse)))
                    throw new ValidationException("revision.duplicate_verse", $"Verse {change.Surah}:{change.Verse} appears twice.");

                if (string.IsNullOrWhiteSpace(change.NewText) || change.NewText.Length > MaxTextLength)
                    throw new ValidationException("revision.invalid_text", $"The text of verse {change.Surah}:{change.Verse} is not valid.");
            }

            if (!await _texts.IsPublishedAsync(command.Kind, command.TargetId, cancellationToken))
                throw new NotFoundException("revision.content_not_found", "The published content was not found.");

            if (await _revisions.HasActiveAsync(command.Kind, command.TargetId, cancellationToken))
                throw new ConflictException("revision.already_active", "Another revision of this content is not finished yet.");

            var current = await _texts.GetTextsAsync(command.Kind, command.TargetId, seen, cancellationToken);
            var changes = new List<ContentChangeDto>();
            foreach (var change in command.Changes)
            {
                if (!current.TryGetValue((change.Surah, change.Verse), out var oldText))
                    throw new ValidationException("revision.unknown_verse", $"Verse {change.Surah}:{change.Verse} has no text to correct.");

                if (oldText == change.NewText)
                    throw new ValidationException("revision.unchanged", $"The text of verse {change.Surah}:{change.Verse} did not change.");

                changes.Add(new ContentChangeDto(change.Surah, change.Verse, oldText, change.NewText));
            }

            var revision = ContentRevision.Submit(
                ContentRevisionId.New(), command.Kind, command.TargetId, command.Reason, changes.Count,
                UserId.From(command.SubmittedBy), _timeProvider.GetUtcNow().UtcDateTime);

            _revisions.Add(revision);
            _texts.AddChanges(revision.Id, changes);
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            return new ContentRevisionDetailDto(ContentRevisionDto.From(revision), changes);
        }
    }

    internal static class RevisionRules
    {
        public static async Task<ContentRevision> RequireAsync(
            IContentRevisionRepository revisions, Guid id, CancellationToken cancellationToken) =>
            await revisions.GetByIdAsync(ContentRevisionId.From(id), cancellationToken)
                ?? throw new NotFoundException("revision.not_found", "The revision was not found.");
    }

    public sealed record Uc51ReviewRevisionCommand(Guid ReviewerId, Guid RevisionId, bool Approve, string? Notes);

    /// <summary>UC-51 Review Content, for a revision. The reviewer must not be the person who submitted it.</summary>
    public sealed class Uc51ReviewRevisionHandler : ICommandHandler<Uc51ReviewRevisionCommand, ContentRevisionDto>
    {
        private readonly IContentRevisionRepository _revisions;
        private readonly IUnitOfWork _unitOfWork;
        private readonly TimeProvider _timeProvider;

        public Uc51ReviewRevisionHandler(IContentRevisionRepository revisions, IUnitOfWork unitOfWork, TimeProvider timeProvider)
        {
            _revisions = revisions;
            _unitOfWork = unitOfWork;
            _timeProvider = timeProvider;
        }

        public async Task<ContentRevisionDto> HandleAsync(Uc51ReviewRevisionCommand command, CancellationToken cancellationToken)
        {
            var revision = await RevisionRules.RequireAsync(_revisions, command.RevisionId, cancellationToken);
            var reviewer = UserId.From(command.ReviewerId);
            var now = _timeProvider.GetUtcNow().UtcDateTime;

            if (command.Approve)
                revision.Approve(reviewer, command.Notes, now);
            else
                revision.Reject(reviewer, command.Notes ?? string.Empty, now);

            await _unitOfWork.SaveChangesAsync(cancellationToken);

            return ContentRevisionDto.From(revision);
        }
    }

    public sealed record Uc52ApplyRevisionCommand(Guid RevisionId);

    /// <summary>UC-52: puts the approved texts into the published content. The old texts stay in the revision.</summary>
    public sealed class Uc52ApplyRevisionHandler : ICommandHandler<Uc52ApplyRevisionCommand, ContentRevisionDto>
    {
        private readonly IContentRevisionRepository _revisions;
        private readonly IContentTexts _texts;
        private readonly IUnitOfWork _unitOfWork;
        private readonly TimeProvider _timeProvider;

        public Uc52ApplyRevisionHandler(
            IContentRevisionRepository revisions, IContentTexts texts, IUnitOfWork unitOfWork, TimeProvider timeProvider)
        {
            _revisions = revisions;
            _texts = texts;
            _unitOfWork = unitOfWork;
            _timeProvider = timeProvider;
        }

        public async Task<ContentRevisionDto> HandleAsync(Uc52ApplyRevisionCommand command, CancellationToken cancellationToken)
        {
            var revision = await RevisionRules.RequireAsync(_revisions, command.RevisionId, cancellationToken);

            if (!await _texts.IsPublishedAsync(revision.Kind, revision.TargetId, cancellationToken))
                throw new ConflictException("revision.content_not_published", "The content is not published any more.");

            // the status check comes first: a revision that is not approved changes nothing
            revision.Apply(_timeProvider.GetUtcNow().UtcDateTime);

            var changes = await _texts.GetChangesAsync(revision.Id, cancellationToken);
            await _texts.ReplaceTextsAsync(revision.Kind, revision.TargetId, changes, cancellationToken);
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            return ContentRevisionDto.From(revision);
        }
    }

    public sealed record ListRevisionsQuery(ContentKind? Kind, Guid? TargetId);

    public sealed record ViewRevisionQuery(Guid RevisionId);

    public sealed class ContentRevisionReadHandlers :
        IQueryHandler<ListRevisionsQuery, ContentRevisionList>,
        IQueryHandler<ViewRevisionQuery, ContentRevisionDetailDto>
    {
        private readonly IContentRevisionQueries _queries;
        private readonly IContentRevisionRepository _revisions;
        private readonly IContentTexts _texts;

        public ContentRevisionReadHandlers(
            IContentRevisionQueries queries, IContentRevisionRepository revisions, IContentTexts texts)
        {
            _queries = queries;
            _revisions = revisions;
            _texts = texts;
        }

        public async Task<ContentRevisionList> HandleAsync(ListRevisionsQuery query, CancellationToken cancellationToken) =>
            new(await _queries.ListAsync(query.Kind, query.TargetId, cancellationToken));

        public async Task<ContentRevisionDetailDto> HandleAsync(ViewRevisionQuery query, CancellationToken cancellationToken)
        {
            var revision = await RevisionRules.RequireAsync(_revisions, query.RevisionId, cancellationToken);

            return new ContentRevisionDetailDto(
                ContentRevisionDto.From(revision), await _texts.GetChangesAsync(revision.Id, cancellationToken));
        }
    }
}
