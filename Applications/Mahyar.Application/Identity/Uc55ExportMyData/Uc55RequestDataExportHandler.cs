using Mahyar.Application.Common;
using Mahyar.Application.Identity.PersonalData;
using Mahyar.Domain.SharedKernel;

namespace Mahyar.Application.Identity.Uc55ExportMyData
{
    public sealed record Uc55RequestDataExportCommand(Guid UserId);

    /// <summary>UC-55 Export My Data: records a request; the package is built in the background.</summary>
    public sealed class Uc55RequestDataExportHandler : ICommandHandler<Uc55RequestDataExportCommand, DataExportSummary>
    {
        private readonly IUserRepository _users;
        private readonly IDataExportStore _exports;
        private readonly IUnitOfWork _unitOfWork;
        private readonly TimeProvider _timeProvider;
        private readonly PersonalDataOptions _options;

        public Uc55RequestDataExportHandler(
            IUserRepository users,
            IDataExportStore exports,
            IUnitOfWork unitOfWork,
            TimeProvider timeProvider,
            PersonalDataOptions options)
        {
            _users = users;
            _exports = exports;
            _unitOfWork = unitOfWork;
            _timeProvider = timeProvider;
            _options = options;
        }

        public async Task<DataExportSummary> HandleAsync(Uc55RequestDataExportCommand command, CancellationToken cancellationToken)
        {
            var userId = UserId.From(command.UserId);
            var user = await _users.GetByIdAsync(userId, cancellationToken)
                ?? throw new NotFoundException("identity.user_not_found", "The user does not exist.");

            var now = _timeProvider.GetUtcNow().UtcDateTime;
            if (user.IsDueForDeletion(now))
                throw new ConflictException("identity.deletion_in_progress", "The account is being deleted.");

            var existing = await _exports.ListAsync(userId, cancellationToken);

            if (existing.Any(e => e.Status == DataExportStatus.Pending))
                throw new ConflictException("identity.export_in_progress", "An export is already being prepared.");

            if (existing.Any(e => e.Status != DataExportStatus.Failed && e.RequestedAtUtc > now - _options.ExportCooldown))
                throw new ConflictException("identity.export_limit_reached", "The export request limit has been reached.");

            var export = new DataExport(userId, now);
            _exports.Add(export);
            user.RequestDataExport();
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            return new DataExportSummary(export.Id, export.Status, export.RequestedAtUtc, null, null);
        }
    }
}
