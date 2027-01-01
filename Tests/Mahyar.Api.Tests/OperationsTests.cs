using System.Net;
using Mahyar.Api.ErrorHandling;
using Microsoft.AspNetCore.Http;

namespace Mahyar.Api.Tests
{
    /// <summary>Sprint 13. None of these needs SQL Server: the databases are unreachable on purpose.</summary>
    public class OperationsTests
    {
        private const string DummyConnectionString =
            "Server=localhost,1;Database=MahyarOpsDummy;User Id=dummy;Password=dummy;TrustServerCertificate=True;Connect Timeout=1";

        [Fact]
        public async Task Liveness_needs_no_database_and_readiness_fails_without_one_and_says_nothing_more()
        {
            using var factory = new MahyarApiFactory(DummyConnectionString);
            using var client = factory.CreateClient();

            var live = await client.GetAsync("/health/live");
            var ready = await client.GetAsync("/health/ready");

            Assert.Equal(HttpStatusCode.OK, live.StatusCode);
            Assert.Equal(HttpStatusCode.ServiceUnavailable, ready.StatusCode);
            Assert.Equal("Unhealthy", await ready.Content.ReadAsStringAsync());
        }

        [Fact]
        public async Task Responses_carry_the_security_headers()
        {
            using var factory = new MahyarApiFactory(DummyConnectionString);
            using var client = factory.CreateClient();

            var response = await client.GetAsync("/health/live");

            Assert.Equal("nosniff", response.Headers.GetValues("X-Content-Type-Options").Single());
            Assert.Equal("DENY", response.Headers.GetValues("X-Frame-Options").Single());
            Assert.Equal("no-referrer", response.Headers.GetValues("Referrer-Policy").Single());
        }

        [Fact]
        public void Cors_origins_must_be_plain_origins()
        {
            using var factory = new MahyarApiFactory(DummyConnectionString,
                new Dictionary<string, string> { ["Cors:AllowedOrigins:0"] = "*" });

            Assert.Throws<InvalidOperationException>(() => factory.CreateClient());
        }

        [Theory]
        [InlineData("fa", "fa")]
        [InlineData("fa-IR,fa;q=0.9,en;q=0.8", "fa")]
        [InlineData("en-US,en;q=0.9", "en")]
        [InlineData("en;q=0.5,fa;q=0.9", "fa")]
        [InlineData("de", "en")]
        [InlineData("", "en")]
        public void Language_follows_Accept_Language(string header, string expected)
        {
            var context = new DefaultHttpContext();
            if (header.Length > 0)
                context.Request.Headers.AcceptLanguage = header;

            Assert.Equal(expected, ProblemDetailsExceptionHandler.Language(context));
        }

        [Fact]
        public void Every_title_exists_in_both_languages_including_429()
        {
            foreach (var status in new[] { 400, 401, 403, 404, 409, 429, 503, 500 })
            {
                Assert.False(string.IsNullOrWhiteSpace(ProblemDetailsExceptionHandler.TitleFor(status, "en")));
                Assert.False(string.IsNullOrWhiteSpace(ProblemDetailsExceptionHandler.TitleFor(status, "fa")));
            }

            Assert.Equal("Too Many Requests", ProblemDetailsExceptionHandler.TitleFor(429));
            Assert.NotEqual("Internal Server Error", ProblemDetailsExceptionHandler.TitleFor(429));
        }
    }
}
