using Mahyar.Application.Common;
using Mahyar.Application.Identity.PersonalData;
using Mahyar.Domain.SharedKernel;

namespace Mahyar.Application.Identity.Uc55ExportMyData
{
    public sealed record Uc55ListDataExportsQuery(Guid UserId);

    /// <summary>UC-55 Export My Data: the caller's export requests and their state.</summary>
    public sealed class Uc55ListDataExportsHandler : IQueryHandler<Uc55ListDataExportsQuery, IReadOnlyList<DataExportSummary>>
    {
        private readonly IDataExportStore _exports;

        public Uc55ListDataExportsHandler(IDataExportStore exports)
        {
            _exports = exports;
        }

        public Task<IReadOnlyList<DataExportSummary>> HandleAsync(Uc55ListDataExportsQuery query, CancellationToken cancellationToken) =>
            _exports.ListAsync(UserId.From(query.UserId), cancellationToken);
    }

    public sealed record Uc55DownloadDataExportQuery(Guid UserId, Guid ExportId);

    public sealed record DataExportFile(string FileName, byte[] Content);

    /// <summary>
    /// UC-55 Export My Data: the package, only for its owner and only while it has not expired. Another user's
    /// export, an unfinished one and an expired one all answer "not found".
    /// </summary>
    public sealed class Uc55DownloadDataExportHandler : IQueryHandler<Uc55DownloadDataExportQuery, DataExportFile>
    {
        private readonly IDataExportStore _exports;
        private readonly TimeProvider _timeProvider;

        public Uc55DownloadDataExportHandler(IDataExportStore exports, TimeProvider timeProvider)
        {
            _exports = exports;
            _timeProvider = timeProvider;
        }

        public async Task<DataExportFile> HandleAsync(Uc55DownloadDataExportQuery query, CancellationToken cancellationToken)
        {
            var export = await _exports.FindOwnedAsync(UserId.From(query.UserId), query.ExportId, cancellationToken);

            if (export is not { Status: DataExportStatus.Ready, Package: { } package }
                || export.ExpiresAtUtc <= _timeProvider.GetUtcNow().UtcDateTime)
            {
                throw new NotFoundException("identity.export_not_found", "There is no export to download.");
            }

            return new DataExportFile($"mahyar-export-{export.RequestedAtUtc:yyyy-MM-dd}.zip", package);
        }
    }
}
