using System.Net;
using System.Net.Http.Json;

namespace Mahyar.Api.Tests.E2E
{
    /// <summary>F46: an account listed in Admin:Emails becomes a content administrator at start-up.</summary>
    [Collection(E2ECollection.Name)]
    public class AdminBootstrapEndToEndTests
    {
        private const string Import = "/api/v1/content/quran/import";

        private readonly E2EFixture _fixture;

        public AdminBootstrapEndToEndTests(E2EFixture fixture)
        {
            _fixture = fixture;
        }

        [SqlServerFact]
        public async Task A_listed_account_gets_the_role_and_an_unlisted_one_does_not()
        {
            var listed = await _fixture.RegisterAndLoginAsync();
            var other = await _fixture.RegisterAndLoginAsync();

            await using var factory = _fixture.CreateFactory(new Dictionary<string, string>
            {
                ["Admin:Emails:0"] = listed.Email.ToUpperInvariant(),
                ["Admin:Emails:1"] = "nobody-" + Guid.NewGuid().ToString("N") + "@example.test",
            });

            // an empty body is rejected as invalid (400), which is only reached with the role (403 without it)
            Assert.Equal(HttpStatusCode.BadRequest, await ImportStatusAsync(factory, listed));
            Assert.Equal(HttpStatusCode.Forbidden, await ImportStatusAsync(factory, other));
        }

        private static async Task<HttpStatusCode> ImportStatusAsync(MahyarApiFactory factory, TestUser user)
        {
            using var anonymous = factory.CreateClient();
            var login = await anonymous.PostAsJsonAsync(
                "/api/v1/identity/login", new Mahyar.Api.Endpoints.LoginRequest(user.Email, user.Password), E2EFixture.Json);
            var token = (await login.Content.ReadFromJsonAsync<Mahyar.Api.Endpoints.LoginResponse>(E2EFixture.Json))!.AccessToken;
            using var client = E2EFixture.WithToken(factory.CreateClient(), token);

            return (await client.PostAsJsonAsync(Import, new { }, E2EFixture.Json)).StatusCode;
        }
    }
}
