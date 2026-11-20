using System.Net;
using System.Net.Http.Json;
using Mahyar.Api.Endpoints;
using Mahyar.Application.QuranContent;
using Mahyar.Application.Reading;
using Mahyar.Application.Reading.Uc21CreateReadingPlan;
using Mahyar.Application.Reading.Uc23StartReadingSession;

namespace Mahyar.Api.Tests.E2E
{
    /// <summary>End-to-end flow and security checks against the real API and a real SQL Server (skipped without ConnectionStrings__Mahyar).</summary>
    [Collection(E2ECollection.Name)]
    public class ApiEndToEndTests
    {
        private readonly E2EFixture _fixture;

        public ApiEndToEndTests(E2EFixture fixture)
        {
            _fixture = fixture;
        }

        [SqlServerFact]
        public async Task Full_flow_from_registration_to_reading_progress()
        {
            // register -> login
            var user = await _fixture.RegisterAndLoginAsync();
            Assert.False(string.IsNullOrWhiteSpace(user.Token));

            // the administrator's import of the 2-surah fixture was done by the fixture
            Assert.Equal(HttpStatusCode.Created, _fixture.ImportStatus);

            // anonymous reading of surah 1
            using var anonymous = _fixture.CreateClient();
            var surahResponse = await anonymous.GetAsync("/api/v1/quran/surahs/1");
            Assert.Equal(HttpStatusCode.OK, surahResponse.StatusCode);
            var surah = await surahResponse.Content.ReadFromJsonAsync<SurahDetailDto>(E2EFixture.Json);
            Assert.NotNull(surah);
            Assert.Equal(1, surah.Surah.Number);
            Assert.Equal(7, surah.Verses.Count);
            Assert.Equal(Enumerable.Range(1, 7), surah.Verses.Select(verse => verse.Verse));

            // create a plan over the imported range -> start a session -> complete it
            using var client = E2EFixture.WithToken(_fixture.CreateClient(), user.Token);
            var planId = await CreatePlanAsync(client);

            var startResponse = await client.PostAsJsonAsync("/api/v1/reading/sessions", new StartReadingSessionRequest(planId), E2EFixture.Json);
            Assert.Equal(HttpStatusCode.Created, startResponse.StatusCode);
            var started = await startResponse.Content.ReadFromJsonAsync<Uc23StartReadingSessionResult>(E2EFixture.Json);
            Assert.NotNull(started);

            var completeResponse = await client.PostAsJsonAsync(
                $"/api/v1/reading/sessions/{started.SessionId}/complete",
                new CompleteReadingSessionRequest(1, 3),
                E2EFixture.Json);
            Assert.Equal(HttpStatusCode.OK, completeResponse.StatusCode);

            // progress shows the plan with progress and one completed session
            var progressResponse = await client.GetAsync("/api/v1/reading/progress");
            Assert.Equal(HttpStatusCode.OK, progressResponse.StatusCode);
            var progress = await progressResponse.Content.ReadFromJsonAsync<ReadingProgressDto>(E2EFixture.Json);
            Assert.NotNull(progress);
            Assert.Equal(1, progress.CompletedSessions);
            var plan = Assert.Single(progress.Plans);
            Assert.Equal(planId, plan.PlanId);
            Assert.True(plan.Percentage > 0, "The plan should show progress after the session.");
        }

        [SqlServerFact]
        public async Task Reading_endpoints_without_a_token_return_401()
        {
            using var client = _fixture.CreateClient();

            var progress = await client.GetAsync("/api/v1/reading/progress");
            var plans = await client.PostAsJsonAsync("/api/v1/reading/plans", NewPlanRequest(), E2EFixture.Json);
            var sessions = await client.PostAsJsonAsync("/api/v1/reading/sessions", new StartReadingSessionRequest(null), E2EFixture.Json);

            Assert.Equal(HttpStatusCode.Unauthorized, progress.StatusCode);
            Assert.Equal(HttpStatusCode.Unauthorized, plans.StatusCode);
            Assert.Equal(HttpStatusCode.Unauthorized, sessions.StatusCode);
        }

        [SqlServerFact]
        public async Task Import_WithNormalUser_Returns403()
        {
            var user = await _fixture.RegisterAndLoginAsync();
            using var client = E2EFixture.WithToken(_fixture.CreateClient(), user.Token);

            var response = await client.PostAsJsonAsync("/api/v1/content/quran/import", E2EFixture.ImportBody(), E2EFixture.Json);

            Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        }

        [SqlServerFact]
        public async Task Import_WithoutToken_Returns401()
        {
            using var client = _fixture.CreateClient();

            var response = await client.PostAsJsonAsync("/api/v1/content/quran/import", E2EFixture.ImportBody(), E2EFixture.Json);

            Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        }

        [SqlServerFact]
        public async Task Progress_OfAnotherUsersPlan_Returns404()
        {
            var userA = await _fixture.RegisterAndLoginAsync();
            var userB = await _fixture.RegisterAndLoginAsync();

            using var clientA = E2EFixture.WithToken(_fixture.CreateClient(), userA.Token);
            var planIdOfA = await CreatePlanAsync(clientA);

            using var clientB = E2EFixture.WithToken(_fixture.CreateClient(), userB.Token);
            var response = await clientB.GetAsync($"/api/v1/reading/progress?planId={planIdOfA}");

            Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);

            // the owner still sees the plan
            var ownResponse = await clientA.GetAsync($"/api/v1/reading/progress?planId={planIdOfA}");
            Assert.Equal(HttpStatusCode.OK, ownResponse.StatusCode);
        }

        private static CreateReadingPlanRequest NewPlanRequest()
        {
            var today = DateOnly.FromDateTime(DateTime.UtcNow);

            // Surah 1, verses 1 to 7 (imported by the fixture), one slot a day for a week.
            return new CreateReadingPlanRequest(1, 1, 1, 7, "Daily", today, today.AddDays(7));
        }

        private static async Task<Guid> CreatePlanAsync(HttpClient client)
        {
            var response = await client.PostAsJsonAsync("/api/v1/reading/plans", NewPlanRequest(), E2EFixture.Json);
            Assert.Equal(HttpStatusCode.Created, response.StatusCode);
            var created = await response.Content.ReadFromJsonAsync<Uc21CreateReadingPlanResult>(E2EFixture.Json);
            Assert.NotNull(created);

            return created.PlanId;
        }
    }
}
