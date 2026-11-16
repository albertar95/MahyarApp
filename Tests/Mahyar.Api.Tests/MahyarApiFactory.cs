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

        public MahyarApiFactory(string connectionString)
        {
            _connectionString = connectionString;
        }

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseEnvironment("Development");
            builder.UseSetting("ConnectionStrings:Mahyar", _connectionString);
            builder.UseSetting("Jwt:SigningKey", _signingKey);
            builder.UseSetting("Jwt:Issuer", "mahyar-api-tests");
            builder.UseSetting("Jwt:Audience", "mahyar-clients-tests");

            builder.UseDefaultServiceProvider(options =>
            {
                options.ValidateScopes = true;
                options.ValidateOnBuild = true;
            });
        }
    }
}
