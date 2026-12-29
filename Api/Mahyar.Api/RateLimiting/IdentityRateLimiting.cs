using System.Globalization;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Net.Http.Headers;

namespace Mahyar.Api.RateLimiting
{
    /// <summary>
    /// Rate limiting of the identity endpoints (F49, security review S6 and S14): a fixed window per client IP.
    /// Limits come from the configuration section "RateLimiting:Identity" (PermitLimit, WindowSeconds).
    /// </summary>
    public static class IdentityRateLimiting
    {
        /// <summary>Name of the policy applied with RequireRateLimiting to register, login and refresh.</summary>
        public const string PolicyName = "identity";

        public const string ConfigurationSection = "RateLimiting:Identity";

        public const string TooManyRequestsCode = "identity.too_many_requests";

        private const int DefaultPermitLimit = 10;
        private const int DefaultWindowSeconds = 60;
        private const string UnknownClient = "unknown";

        /// <summary>
        /// Adds the rate limiter and the "identity" policy. Throws InvalidOperationException at startup when
        /// PermitLimit or WindowSeconds is not a positive number.
        /// </summary>
        public static IServiceCollection AddIdentityRateLimiting(this IServiceCollection services, IConfiguration configuration)
        {
            ArgumentNullException.ThrowIfNull(services);
            ArgumentNullException.ThrowIfNull(configuration);

            var section = configuration.GetSection(ConfigurationSection);
            var permitLimit = section.GetValue<int?>("PermitLimit") ?? DefaultPermitLimit;
            var windowSeconds = section.GetValue<int?>("WindowSeconds") ?? DefaultWindowSeconds;
            if (permitLimit <= 0)
            {
                throw new InvalidOperationException(ConfigurationSection + ":PermitLimit must be greater than zero.");
            }

            if (windowSeconds <= 0)
            {
                throw new InvalidOperationException(ConfigurationSection + ":WindowSeconds must be greater than zero.");
            }

            var window = TimeSpan.FromSeconds(windowSeconds);

            services.AddRateLimiter(options =>
            {
                options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

                options.AddPolicy(PolicyName, httpContext =>
                    RateLimitPartition.GetFixedWindowLimiter(
                        httpContext.Connection.RemoteIpAddress?.ToString() ?? UnknownClient,
                        _ => new FixedWindowRateLimiterOptions
                        {
                            PermitLimit = permitLimit,
                            Window = window,
                            QueueLimit = 0,
                            AutoReplenishment = true,
                        }));

                options.OnRejected = async (context, cancellationToken) =>
                {
                    var httpContext = context.HttpContext;
                    httpContext.Response.StatusCode = StatusCodes.Status429TooManyRequests;
                    httpContext.Response.Headers.ContentLanguage = Mahyar.Api.ErrorHandling.ProblemDetailsExceptionHandler.Language(httpContext);

                    if (context.Lease.TryGetMetadata(MetadataName.RetryAfter, out var retryAfter))
                    {
                        httpContext.Response.Headers[HeaderNames.RetryAfter] =
                            ((int)Math.Ceiling(retryAfter.TotalSeconds)).ToString(CultureInfo.InvariantCulture);
                    }

                    // Same shape as the other problem responses (ADR-003 point 4): status, title, instance, code, traceId; no detail.
                    var problem = new ProblemDetails
                    {
                        Status = StatusCodes.Status429TooManyRequests,
                        Title = Mahyar.Api.ErrorHandling.ProblemDetailsExceptionHandler.TitleFor(
                            StatusCodes.Status429TooManyRequests,
                            Mahyar.Api.ErrorHandling.ProblemDetailsExceptionHandler.Language(httpContext)),
                        Instance = httpContext.Request.Path.Value,
                    };
                    problem.Extensions["code"] = TooManyRequestsCode;
                    problem.Extensions["traceId"] = httpContext.TraceIdentifier;

                    await httpContext.RequestServices.GetRequiredService<IProblemDetailsService>().WriteAsync(new ProblemDetailsContext
                    {
                        HttpContext = httpContext,
                        ProblemDetails = problem,
                    });
                };
            });

            return services;
        }
    }
}
