using System.IO.Compression;
using System.Text.Json;
using System.Text.Json.Serialization;
using Mahyar.Application.Common;
using Mahyar.Domain.SharedKernel;

namespace Mahyar.Application.Identity.PersonalData
{
    /// <summary>
    /// UC-55 background work: builds the package of a pending export (a zip of one JSON file per context and a
    /// manifest) and removes expired exports. If any context cannot be read the whole export fails.
    /// </summary>
    public sealed class DataExportProcessor
    {
        public const int SchemaVersion = 1;

        private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
        {
            WriteIndented = true,
            Converters = { new JsonStringEnumConverter() },
        };

        private readonly IDataExportStore _exports;
        private readonly IEnumerable<IPersonalDataSection> _sections;
        private readonly IUnitOfWork _unitOfWork;
        private readonly TimeProvider _timeProvider;
        private readonly PersonalDataOptions _options;

        public DataExportProcessor(
            IDataExportStore exports,
            IEnumerable<IPersonalDataSection> sections,
            IUnitOfWork unitOfWork,
            TimeProvider timeProvider,
            PersonalDataOptions options)
        {
            _exports = exports;
            _sections = sections;
            _unitOfWork = unitOfWork;
            _timeProvider = timeProvider;
            _options = options;
        }

        public Task<IReadOnlyList<Guid>> ListPendingAsync(CancellationToken cancellationToken) =>
            _exports.ListPendingIdsAsync(_options.BatchSize, cancellationToken);

        public Task<int> DeleteExpiredAsync(CancellationToken cancellationToken) =>
            _exports.DeleteExpiredAsync(_timeProvider.GetUtcNow().UtcDateTime, cancellationToken);

        /// <summary>
        /// Builds one export. Returns false when it failed, with <paramref name="onError"/> told why;
        /// cancellation propagates and leaves the export pending.
        /// </summary>
        public async Task<bool> ProcessAsync(Guid exportId, Action<Exception>? onError, CancellationToken cancellationToken)
        {
            var export = await _exports.FindAsync(exportId, cancellationToken);
            if (export is null || export.Status != DataExportStatus.Pending)
            {
                return true;
            }

            byte[]? package = null;
            try
            {
                package = await BuildAsync(export.UserId, cancellationToken);
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception exception)
            {
                onError?.Invoke(exception);
            }

            var now = _timeProvider.GetUtcNow().UtcDateTime;
            if (package is null)
            {
                export.Fail(now, _options.ExportLifetime);
            }
            else
            {
                export.Complete(package, now, _options.ExportLifetime);
            }

            await _unitOfWork.SaveChangesAsync(cancellationToken);

            return package is not null;
        }

        private async Task<byte[]> BuildAsync(UserId userId, CancellationToken cancellationToken)
        {
            using var buffer = new MemoryStream();
            using (var archive = new ZipArchive(buffer, ZipArchiveMode.Create, leaveOpen: true))
            {
                var files = new List<string>();
                foreach (var section in _sections)
                {
                    var data = await section.CollectAsync(userId, cancellationToken);
                    var file = section.Name + ".json";
                    Write(archive, file, data);
                    files.Add(file);
                }

                Write(archive, "manifest.json", new
                {
                    SchemaVersion,
                    CreatedAtUtc = _timeProvider.GetUtcNow().UtcDateTime,
                    Files = files,
                });
            }

            return buffer.ToArray();
        }

        private static void Write(ZipArchive archive, string name, object data)
        {
            using var stream = archive.CreateEntry(name).Open();
            JsonSerializer.Serialize(stream, data, data.GetType(), Json);
        }
    }
}
