using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Mahyar.Application.Reminders;
using Microsoft.Extensions.DependencyInjection;

namespace Mahyar.Api.Tests.E2E
{
    /// <summary>UC-42 and UC-43 on a real SQL Server.</summary>
    [Collection(E2ECollection.Name)]
    public class ReminderEndToEndTests
    {
        private const string Reminders = "/api/v1/reminders";
        private const string Notifications = "/api/v1/notifications";

        private readonly E2EFixture _fixture;

        public ReminderEndToEndTests(E2EFixture fixture)
        {
            _fixture = fixture;
        }

        private static object Body(string time = "07:30:00", string zone = "Asia/Tehran", string[]? days = null, string? message = null, Guid? plan = null) =>
            new { timeOfDay = time, timeZone = zone, days = days ?? Array.Empty<string>(), message, readingPlanId = plan };

        [SqlServerFact]
        public async Task A_reminder_is_created_changed_disabled_and_deleted()
        {
            var user = await _fixture.RegisterAndLoginAsync();
            using var client = E2EFixture.WithToken(_fixture.CreateClient(), user.Token);

            var create = await client.PostAsJsonAsync(Reminders, Body(days: new[] { "Saturday", "Monday" }, message: "Read"), E2EFixture.Json);
            Assert.Equal(HttpStatusCode.Created, create.StatusCode);
            var created = await ReadAsync(create);
            var id = created.GetProperty("id").GetGuid();
            Assert.True(created.GetProperty("isEnabled").GetBoolean());
            Assert.Equal(2, created.GetProperty("days").GetArrayLength());
            Assert.Equal(JsonValueKind.String, created.GetProperty("nextDueUtc").ValueKind);

            // validation
            Assert.Equal(HttpStatusCode.BadRequest, (await client.PostAsJsonAsync(Reminders, Body(zone: "Mars/Base"), E2EFixture.Json)).StatusCode);
            Assert.Equal(HttpStatusCode.BadRequest, (await client.PostAsJsonAsync(Reminders, Body(message: new string('x', 201)), E2EFixture.Json)).StatusCode);
            Assert.Equal(HttpStatusCode.NotFound, (await client.PostAsJsonAsync(Reminders, Body(plan: Guid.NewGuid()), E2EFixture.Json)).StatusCode);

            var update = await client.PutAsJsonAsync($"{Reminders}/{id}", Body(time: "21:15:00", zone: "Europe/London"), E2EFixture.Json);
            Assert.Equal(HttpStatusCode.OK, update.StatusCode);
            var updated = await ReadAsync(update);
            Assert.Equal("21:15:00", updated.GetProperty("timeOfDay").GetString());
            Assert.Equal(7, updated.GetProperty("days").GetArrayLength());

            var disabled = await ReadAsync(await client.PostAsync($"{Reminders}/{id}/disable", null));
            Assert.False(disabled.GetProperty("isEnabled").GetBoolean());
            Assert.Equal(JsonValueKind.Null, disabled.GetProperty("nextDueUtc").ValueKind);
            var enabled = await ReadAsync(await client.PostAsync($"{Reminders}/{id}/enable", null));
            Assert.True(enabled.GetProperty("isEnabled").GetBoolean());

            Assert.Equal(1, (await ReadAsync(await client.GetAsync(Reminders))).GetProperty("items").GetArrayLength());

            Assert.Equal(HttpStatusCode.NoContent, (await client.DeleteAsync($"{Reminders}/{id}")).StatusCode);
            Assert.Equal(HttpStatusCode.NotFound, (await client.DeleteAsync($"{Reminders}/{id}")).StatusCode);
            Assert.Equal(0, (await ReadAsync(await client.GetAsync(Reminders))).GetProperty("items").GetArrayLength());
        }

        [SqlServerFact]
        public async Task A_user_has_at_most_ten_reminders_and_sees_only_their_own()
        {
            var first = await _fixture.RegisterAndLoginAsync();
            var second = await _fixture.RegisterAndLoginAsync();
            using var a = E2EFixture.WithToken(_fixture.CreateClient(), first.Token);
            using var b = E2EFixture.WithToken(_fixture.CreateClient(), second.Token);
            using var anonymous = _fixture.CreateClient();

            Guid firstId = default;
            for (var i = 0; i < ReminderLimits.PerUser; i++)
            {
                var response = await a.PostAsJsonAsync(Reminders, Body(), E2EFixture.Json);
                Assert.Equal(HttpStatusCode.Created, response.StatusCode);
                if (i == 0)
                    firstId = (await ReadAsync(response)).GetProperty("id").GetGuid();
            }

            Assert.Equal(HttpStatusCode.Conflict, (await a.PostAsJsonAsync(Reminders, Body(), E2EFixture.Json)).StatusCode);

            // the other user cannot see, change or delete them
            Assert.Equal(0, (await ReadAsync(await b.GetAsync(Reminders))).GetProperty("items").GetArrayLength());
            Assert.Equal(HttpStatusCode.NotFound, (await b.PutAsJsonAsync($"{Reminders}/{firstId}", Body(), E2EFixture.Json)).StatusCode);
            Assert.Equal(HttpStatusCode.NotFound, (await b.PostAsync($"{Reminders}/{firstId}/disable", null)).StatusCode);
            Assert.Equal(HttpStatusCode.NotFound, (await b.DeleteAsync($"{Reminders}/{firstId}")).StatusCode);

            Assert.Equal(HttpStatusCode.Unauthorized, (await anonymous.GetAsync(Reminders)).StatusCode);
            Assert.Equal(HttpStatusCode.Unauthorized, (await anonymous.GetAsync(Notifications)).StatusCode);
        }

        [SqlServerFact]
        public async Task A_due_reminder_is_delivered_once_as_a_notification_that_can_be_read()
        {
            var user = await _fixture.RegisterAndLoginAsync();
            var other = await _fixture.RegisterAndLoginAsync();
            using var client = E2EFixture.WithToken(_fixture.CreateClient(), user.Token);
            using var otherClient = E2EFixture.WithToken(_fixture.CreateClient(), other.Token);

            var created = await ReadAsync(await client.PostAsJsonAsync(Reminders, Body(message: "Time to read"), E2EFixture.Json));
            var id = created.GetProperty("id").GetGuid();

            // nothing is due yet
            Assert.Equal(0, (await ReadAsync(await client.GetAsync(Notifications))).GetProperty("items").GetArrayLength());

            // make it due, then run the delivery the way the background service does
            await _fixture.ExecuteSqlAsync($"UPDATE [study].[Reminders] SET [NextDueUtc] = DATEADD(minute, -5, SYSUTCDATETIME()) WHERE [Id] = '{id}'");
            await DeliverAsync();

            var list = await ReadAsync(await client.GetAsync(Notifications));
            Assert.Equal(1, list.GetProperty("items").GetArrayLength());
            var notification = list.GetProperty("items")[0];
            Assert.Equal("reading_reminder", notification.GetProperty("kind").GetString());
            Assert.Equal("Time to read", notification.GetProperty("message").GetString());
            Assert.Equal(id, notification.GetProperty("reminderId").GetGuid());
            Assert.Equal(1, (await ReadAsync(await client.GetAsync($"{Notifications}/unread-count"))).GetProperty("count").GetInt32());

            // delivering again does nothing: the reminder moved to its next time
            await DeliverAsync();
            Assert.Equal(1, (await ReadAsync(await client.GetAsync(Notifications))).GetProperty("items").GetArrayLength());
            var reminder = (await ReadAsync(await client.GetAsync(Reminders))).GetProperty("items")[0];
            Assert.Equal(JsonValueKind.String, reminder.GetProperty("lastDeliveredAtUtc").ValueKind);

            // only the owner sees and reads it
            var notificationId = notification.GetProperty("id").GetGuid();
            Assert.Equal(0, (await ReadAsync(await otherClient.GetAsync(Notifications))).GetProperty("items").GetArrayLength());
            Assert.Equal(HttpStatusCode.NotFound, (await otherClient.PostAsync($"{Notifications}/{notificationId}/read", null)).StatusCode);

            var read = await ReadAsync(await client.PostAsync($"{Notifications}/{notificationId}/read", null));
            Assert.Equal(JsonValueKind.String, read.GetProperty("readAtUtc").ValueKind);
            Assert.Equal(0, (await ReadAsync(await client.GetAsync($"{Notifications}/unread-count"))).GetProperty("count").GetInt32());
            Assert.Equal(0, (await ReadAsync(await client.GetAsync($"{Notifications}?unreadOnly=true"))).GetProperty("items").GetArrayLength());

            // a disabled reminder is not delivered
            await client.PostAsync($"{Reminders}/{id}/disable", null);
            await _fixture.ExecuteSqlAsync($"UPDATE [study].[Reminders] SET [NextDueUtc] = DATEADD(minute, -5, SYSUTCDATETIME()) WHERE [Id] = '{id}'");
            await DeliverAsync();
            Assert.Equal(1, (await ReadAsync(await client.GetAsync(Notifications))).GetProperty("items").GetArrayLength());
        }

        private async Task DeliverAsync()
        {
            using var scope = _fixture.CreateScope();
            await scope.ServiceProvider.GetRequiredService<ReminderDeliveryService>().DeliverDueAsync(CancellationToken.None);
        }

        private static async Task<JsonElement> ReadAsync(HttpResponseMessage response)
        {
            using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
            return document.RootElement.Clone();
        }
    }
}
