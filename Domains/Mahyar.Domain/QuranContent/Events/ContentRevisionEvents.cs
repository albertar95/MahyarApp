using Mahyar.Domain.Common;

namespace Mahyar.Domain.QuranContent.Events
{
    // UC-52 Update Content
    public sealed record ContentRevisionCreated(ContentRevisionId RevisionId, ContentKind Kind, System.Guid TargetId) : DomainEvent;

    public sealed record ContentRevisionApplied(ContentRevisionId RevisionId, ContentKind Kind, System.Guid TargetId) : DomainEvent;
}
