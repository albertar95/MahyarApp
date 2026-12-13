namespace Mahyar.Application.Identity.PersonalData
{
    /// <summary>Numbers of UC-55 and UC-56 (decision D46) and the timing of the background jobs.</summary>
    public sealed class PersonalDataOptions
    {
        public TimeSpan DeletionGracePeriod { get; set; } = TimeSpan.FromDays(30);

        /// <summary>
        /// Deletion starts this long after the grace period ends, so that a cancellation or an export request
        /// accepted just before the end is saved before anything is destroyed.
        /// </summary>
        public TimeSpan DeletionSafetyDelay { get; set; } = TimeSpan.FromMinutes(5);

        public TimeSpan ExportLifetime { get; set; } = TimeSpan.FromDays(7);

        /// <summary>At most one export request in this window; failed exports do not count.</summary>
        public TimeSpan ExportCooldown { get; set; } = TimeSpan.FromHours(24);

        public TimeSpan ExportInterval { get; set; } = TimeSpan.FromMinutes(1);

        public TimeSpan DeletionInterval { get; set; } = TimeSpan.FromHours(1);

        public int BatchSize { get; set; } = 50;
    }
}
