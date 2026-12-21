using Mahyar.Application.Common;
using Mahyar.Application.QuranContent.Uc48ImportQuranContent;
using Mahyar.Application.Search;

namespace Mahyar.Api.Search
{
    /// <summary>
    /// UC-53, incremental: wraps the Quran import and indexes the Arabic text after it was saved. A failure to
    /// index does not undo the import; the administrator can rebuild the index.
    /// </summary>
    public sealed class IndexingQuranImportHandler : ICommandHandler<Uc48ImportQuranContentCommand, Uc48ImportQuranContentResult>
    {
        private readonly Uc48ImportQuranContentHandler _inner;
        private readonly SearchIndexer _indexer;
        private readonly ILogger<IndexingQuranImportHandler> _logger;

        public IndexingQuranImportHandler(
            Uc48ImportQuranContentHandler inner, SearchIndexer indexer, ILogger<IndexingQuranImportHandler> logger)
        {
            _inner = inner;
            _indexer = indexer;
            _logger = logger;
        }

        public async Task<Uc48ImportQuranContentResult> HandleAsync(
            Uc48ImportQuranContentCommand command, CancellationToken cancellationToken)
        {
            var result = await _inner.HandleAsync(command, cancellationToken);

            try
            {
                await _indexer.IndexQuranAsync(cancellationToken);
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                _logger.LogError(exception, "The search index could not be updated; rebuild it.");
            }

            return result;
        }
    }
}
