using Mahyar.Application.Common;
using Mahyar.Application.ContentRevisions;
using Mahyar.Application.Search;
using Mahyar.Domain.QuranContent.Events;

namespace Mahyar.Api.Search
{
    /// <summary>
    /// UC-53, incremental: after content is published or corrected the index is updated. The content is already
    /// saved, so a failure here must not fail the request; the administrator can rebuild the index.
    /// </summary>
    public sealed class SearchIndexEventHandlers :
        IDomainEventHandler<TranslationPublished>,
        IDomainEventHandler<TafsirPublished>,
        IDomainEventHandler<ContentRevisionApplied>
    {
        private readonly SearchIndexer _indexer;
        private readonly IContentTexts _texts;
        private readonly ILogger<SearchIndexEventHandlers> _logger;

        public SearchIndexEventHandlers(
            SearchIndexer indexer, IContentTexts texts, ILogger<SearchIndexEventHandlers> logger)
        {
            _indexer = indexer;
            _texts = texts;
            _logger = logger;
        }

        public Task HandleAsync(TranslationPublished domainEvent, CancellationToken cancellationToken) =>
            SafeAsync(() => _indexer.IndexTranslationAsync(domainEvent.TranslationId.Value, cancellationToken));

        public Task HandleAsync(TafsirPublished domainEvent, CancellationToken cancellationToken) =>
            SafeAsync(() => _indexer.IndexTafsirAsync(domainEvent.TafsirId.Value, cancellationToken));

        public Task HandleAsync(ContentRevisionApplied domainEvent, CancellationToken cancellationToken) =>
            SafeAsync(async () =>
            {
                var changes = await _texts.GetChangesAsync(domainEvent.RevisionId, cancellationToken);
                await _indexer.ApplyRevisionAsync(domainEvent.Kind, domainEvent.TargetId, changes, cancellationToken);
            });

        private async Task SafeAsync(Func<Task> action)
        {
            try
            {
                await action();
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                _logger.LogError(exception, "The search index could not be updated; rebuild it.");
            }
        }
    }
}
