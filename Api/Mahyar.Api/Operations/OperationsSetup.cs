using System.Diagnostics.Metrics;
using System.Net;
using Mahyar.Infrastructure.Identity;
using Mahyar.Persistence;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace Mahyar.Api.Operations
{
    /// <summary>
    /// Sprint 13 — what a host needs to run the API in production: health checks, real client addresses behind a
    /// proxy, security headers, a CORS list, structured logs and counters. Every switch is a configuration value and
    /// the defaults change nothing for a plain deployment.
    /// </summary>
    public static class OperationsSetup
    {
        public const string CorsPolicy = "mahyar-clients";

        public static void AddMahyarOperations(this WebApplicationBuilder builder)
        {
            // Logs as one JSON object per line when "Logging:Json" is true (for a log collector); plain text otherwise.
            if (builder.Configuration.GetValue<bool>("Logging:Json"))
            {
                builder.Logging.ClearProviders();
                builder.Logging.AddJsonConsole(options =>
                {
                    options.IncludeScopes = true;
                    options.UseUtcTimestamp = true;
                    options.TimestampFormat = "yyyy-MM-ddTHH:mm:ss.fffZ ";
                });
            }

            // "live" says the process runs; "ready" also needs both databases
            builder.Services.AddHealthChecks()
                .AddCheck<DatabasesHealthCheck>("databases", tags: new[] { "ready" });
            builder.Services.AddSingleton<MahyarMetrics>();

            // Behind a reverse proxy every request has the proxy's address. The forwarded headers are trusted only
            // from the proxies listed in "ForwardedHeaders:KnownProxies" (anyone else could fake the client address).
            var proxies = builder.Configuration.GetSection("ForwardedHeaders:KnownProxies").Get<string[]>() ?? Array.Empty<string>();
            if (proxies.Length > 0)
            {
                builder.Services.Configure<ForwardedHeadersOptions>(options =>
                {
                    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
                    options.ForwardLimit = 1;
                    options.KnownProxies.Clear();
                    options.KnownNetworks.Clear();
                    foreach (var proxy in proxies)
                    {
                        if (!IPAddress.TryParse(proxy, out var address))
                            throw new InvalidOperationException($"ForwardedHeaders:KnownProxies has an invalid address: {proxy}");

                        options.KnownProxies.Add(address);
                    }
                });
            }

            // CORS stays closed until the origins of the client apps are listed ("Cors:AllowedOrigins", OD10).
            var origins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? Array.Empty<string>();
            if (origins.Length > 0)
            {
                foreach (var origin in origins)
                {
                    if (!Uri.TryCreate(origin, UriKind.Absolute, out var uri) || uri.AbsolutePath != "/" || origin == "*")
                        throw new InvalidOperationException($"Cors:AllowedOrigins must be plain origins such as https://app.example: {origin}");
                }

                builder.Services.AddCors(options => options.AddPolicy(CorsPolicy, policy => policy
                    .WithOrigins(origins)
                    .WithHeaders("Authorization", "Content-Type", "Accept-Language")
                    .WithMethods("GET", "POST", "PUT", "DELETE")
                    .WithExposedHeaders("Content-Language")));
            }
        }

        /// <summary>Must come first in the pipeline, so that everything after sees the real client address and scheme.</summary>
        public static void UseMahyarForwardedHeaders(this WebApplication app)
        {
            var proxies = app.Configuration.GetSection("ForwardedHeaders:KnownProxies").Get<string[]>() ?? Array.Empty<string>();
            if (proxies.Length > 0)
                app.UseForwardedHeaders();
        }

        public static void UseMahyarOperations(this WebApplication app)
        {
            // an API answers data, not pages: browsers must not guess types, frame it, or send referrers
            app.Use(async (context, next) =>
            {
                var headers = context.Response.Headers;
                headers["X-Content-Type-Options"] = "nosniff";
                headers["X-Frame-Options"] = "DENY";
                headers["Referrer-Policy"] = "no-referrer";
                if (!app.Environment.IsDevelopment())
                    headers["Content-Security-Policy"] = "default-src 'none'; frame-ancestors 'none'";

                await next();
            });

            var origins = app.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? Array.Empty<string>();
            if (origins.Length > 0)
                app.UseCors(CorsPolicy);
        }

        public static void MapMahyarHealth(this WebApplication app)
        {
            app.MapHealthChecks("/health/live", new() { Predicate = _ => false }).AllowAnonymous();
            app.MapHealthChecks("/health/ready", new() { Predicate = check => check.Tags.Contains("ready") }).AllowAnonymous();
        }
    }

    /// <summary>Ready only when both databases answer. The answer is "Healthy" or "Unhealthy"; no detail leaves the server.</summary>
    public sealed class DatabasesHealthCheck : IHealthCheck
    {
        private readonly MahyarDbContext _main;
        private readonly MahyarIdentityDbContext _identity;

        public DatabasesHealthCheck(MahyarDbContext main, MahyarIdentityDbContext identity)
        {
            _main = main;
            _identity = identity;
        }

        public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
        {
            try
            {
                var main = await _main.Database.CanConnectAsync(cancellationToken);
                var identity = await _identity.Database.CanConnectAsync(cancellationToken);

                return main && identity ? HealthCheckResult.Healthy() : HealthCheckResult.Unhealthy();
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                return HealthCheckResult.Unhealthy(exception: exception);
            }
        }
    }

    /// <summary>Counters for "dotnet-counters monitor --counters Mahyar" or any OpenTelemetry collector the host adds.</summary>
    public sealed class MahyarMetrics
    {
        public const string MeterName = "Mahyar";

        private readonly Counter<long> _remindersDelivered;
        private readonly Counter<long> _unhandledErrors;

        public MahyarMetrics(IMeterFactory meterFactory)
        {
            var meter = meterFactory.Create(MeterName);
            _remindersDelivered = meter.CreateCounter<long>("mahyar.reminders.delivered", description: "Reminders delivered as notifications");
            _unhandledErrors = meter.CreateCounter<long>("mahyar.errors.unhandled", description: "Requests that ended with an unhandled error");
        }

        public void RemindersDelivered(int count) => _remindersDelivered.Add(count);

        public void UnhandledError() => _unhandledErrors.Add(1);
    }
}
