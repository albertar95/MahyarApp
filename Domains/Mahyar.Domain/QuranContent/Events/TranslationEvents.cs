using Mahyar.Domain.Common;
using Mahyar.Domain.SharedKernel;

namespace Mahyar.Domain.QuranContent.Events
{
    // UC-51 Review Content (approved)
    public sealed record ContentApproved(TranslationId TranslationId, UserId ReviewerId) : DomainEvent;

    // UC-51 Review Content (rejected)
    public sealed record ContentRejected(TranslationId TranslationId, UserId ReviewerId) : DomainEvent;

    // UC-49 Publish Translation
    public sealed record TranslationPublished(TranslationId TranslationId, Language Language) : DomainEvent;
}
