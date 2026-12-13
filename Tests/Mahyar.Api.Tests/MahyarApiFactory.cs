using System.Security.Cryptography;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace Mahyar.Api.Tests
{
    /// <summary>
    /// Starts the real API in memory. The connection string and the JWT signing key are given as host settings
    /// (they are read while Program.cs builds the host). The signing key is random for every factory; no secret is stored in code.
    /// </summary>
    public sealed class MahyarApiFactory : WebApplicationFactory<Program>
    {
        private readonly string _connectionString;
        private readonly string _signingKey = Convert.ToBase64String(RandomNumberGenerator.GetBytes(64));

        private readonly IReadOnlyDictionary<string, string> _extraSettings;

        /// <summary>
        /// Settings that override the defaults below, for a test that needs its own configuration (for example a low rate limit).
        /// </summary>
        public MahyarApiFactory(string connectionString, IReadOnlyDictionary<string, string>? extraSettings = null)
        {
            _connectionString = connectionString;
            _extraSettings = extraSettings ?? new Dictionary<string, string>();
        }

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseEnvironment("Development");
            builder.UseSetting("ConnectionStrings:Mahyar", _connectionString);
            builder.UseSetting("Jwt:SigningKey", _signingKey);
            builder.UseSetting("Jwt:Issuer", "mahyar-api-tests");
            builder.UseSetting("Jwt:Audience", "mahyar-clients-tests");

            // F56: a high limit so the many requests of the shared end-to-end tests are never rate limited.
            builder.UseSetting("RateLimiting:Identity:PermitLimit", "1000");

            // UC-55/56: background jobs off (zero interval) unless a test turns them on.
            builder.UseSetting("PersonalData:ExportInterval", "00:00:00");
            builder.UseSetting("PersonalData:DeletionInterval", "00:00:00");

            foreach (var setting in _extraSettings)
            {
                builder.UseSetting(setting.Key, setting.Value);
            }

            builder.UseDefaultServiceProvider(options =>
            {
                options.ValidateScopes = true;
                options.ValidateOnBuild = true;
            });
        }
    }
}
