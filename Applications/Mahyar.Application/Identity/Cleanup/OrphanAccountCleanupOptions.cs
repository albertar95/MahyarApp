namespace Mahyar.Application.Identity.Cleanup
{
    /// <summary>
    /// Settings of the periodic clean-up of abandoned registrations (ADR-002 point 3, finding S3).
    /// </summary>
    public sealed class OrphanAccountCleanupOptions
    {
        public bool Enabled { get; set; } = true;

        public TimeSpan Interval { get; set; } = TimeSpan.FromHours(1);

        public TimeSpan MinimumAge { get; set; } = TimeSpan.FromHours(24);

        public int BatchSize { get; set; } = 100;
    }
}
