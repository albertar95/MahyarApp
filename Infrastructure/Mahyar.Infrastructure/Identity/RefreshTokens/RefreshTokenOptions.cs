namespace Mahyar.Infrastructure.Identity.RefreshTokens
{
    /// <summary>Lifetimes of refresh tokens (ADR-002 points 5 and 7, F55).</summary>
    public sealed class RefreshTokenOptions
    {
        /// <summary>Lifetime of each token; every rotation starts a new one (sliding).</summary>
        public TimeSpan SlidingLifetime { get; set; } = TimeSpan.FromDays(30);

        /// <summary>Absolute limit for a family, counted from the sign-in.</summary>
        public TimeSpan AbsoluteLifetime { get; set; } = TimeSpan.FromDays(90);
    }
}
