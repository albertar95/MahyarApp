using System.Threading.RateLimiting;
using Microsoft.AspNetCore.RateLimiting;

namespace Mahyar.Api.RateLimiting
{
    /// <summary>
    /// The anonymous search costs more than a read. Limits come from "RateLimiting:Search" (PermitLimit,
    /// WindowSeconds); the rejection answer is the one of the other policies (429).
    /// </summary>
    public static class SearchRateLimiting
    {
        public const string PolicyName = "search";

        public static IServiceCollection AddSearchRateLimiting(this IServiceCollection services, IConfiguration configuration)
        {
            var section = configuration.GetSection("RateLimiting:Search");
            var permitLimit = section.GetValue<int?>("PermitLimit") ?? 30;
            var windowSeconds = section.GetValue<int?>("WindowSeconds") ?? 60;
            if (permitLimit <= 0 || windowSeconds <= 0)
                throw new InvalidOperationException("RateLimiting:Search needs a positive PermitLimit and WindowSeconds.");

            services.AddRateLimiter(options => options.AddPolicy(PolicyName, httpContext =>
                RateLimitPartition.GetFixedWindowLimiter(
                    httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                    _ => new FixedWindowRateLimiterOptions
                    {
                        PermitLimit = permitLimit,
                        Window = TimeSpan.FromSeconds(windowSeconds),
                        QueueLimit = 0,
                        AutoReplenishment = true,
                    })));

            return services;
        }
    }
}
