using Mahyar.Domain.SharedKernel;

namespace Mahyar.Application.Identity.PersonalData
{
    public enum DataExportStatus
    {
        Pending = 0,
        Ready = 1,
        Failed = 2
    }

    /// <summary>One export request and, once built, its package (UC-55). The package is deleted with the row at expiry.</summary>
    public sealed class DataExport
    {
        public Guid Id { get; private set; }
        public UserId UserId { get; private set; }
        public DataExportStatus Status { get; private set; }
        public DateTime RequestedAtUtc { get; private set; }
        public DateTime? CompletedAtUtc { get; private set; }

        /// <summary>When the row is removed: the end of the download link, or of the record of a failure.</summary>
        public DateTime? ExpiresAtUtc { get; private set; }

        public byte[]? Package { get; private set; }

        // EF Core materialisation only.
        private DataExport()
        {
        }

        public DataExport(UserId userId, DateTime requestedAtUtc)
        {
            Id = Guid.NewGuid();
            UserId = userId;
            Status = DataExportStatus.Pending;
            RequestedAtUtc = requestedAtUtc;
        }

        public void Complete(byte[] package, DateTime nowUtc, TimeSpan lifetime)
        {
            EnsurePending();

            Package = package;
            Status = DataExportStatus.Ready;
            CompletedAtUtc = nowUtc;
            ExpiresAtUtc = nowUtc + lifetime;
        }

        public void Fail(DateTime nowUtc, TimeSpan lifetime)
        {
            EnsurePending();

            Status = DataExportStatus.Failed;
            CompletedAtUtc = nowUtc;
            ExpiresAtUtc = nowUtc + lifetime;
        }

        private void EnsurePending()
        {
            if (Status != DataExportStatus.Pending)
                throw new InvalidOperationException("Only a pending export can be finished.");
        }
    }

    /// <summary>An export without its package.</summary>
    public sealed record DataExportSummary(
        Guid Id,
        DataExportStatus Status,
        DateTime RequestedAtUtc,
        DateTime? CompletedAtUtc,
        DateTime? ExpiresAtUtc);
}
