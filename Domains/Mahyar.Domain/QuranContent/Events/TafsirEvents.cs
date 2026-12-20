using Mahyar.Domain.Common;
using Mahyar.Domain.SharedKernel;

namespace Mahyar.Domain.QuranContent.Events
{
    // UC-51 Review Content (approved)
    public sealed record TafsirApproved(TafsirId TafsirId, UserId ReviewerId) : DomainEvent;

    // UC-51 Review Content (rejected)
    public sealed record TafsirRejected(TafsirId TafsirId, UserId ReviewerId) : DomainEvent;

    // UC-50 Publish Tafsir
    public sealed record TafsirPublished(TafsirId TafsirId, Language Language) : DomainEvent;
}
