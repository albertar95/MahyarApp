using System;
using System.Linq;
using Mahyar.Domain.Reminders;
using Mahyar.Domain.Reminders.Events;
using Mahyar.Domain.SharedKernel;
using Xunit;

namespace Mahyar.Domain.Tests.Reminders
{
    public class ReminderTests
    {
        private static readonly UserId User = UserId.New();
        private static readonly TimeZoneId Tehran = TimeZoneId.Create("Asia/Tehran");

        private static DateTime Utc(int y, int m, int d, int h, int min) => new(y, m, d, h, min, 0, DateTimeKind.Utc);

        private static Reminder Daily(DateTime now, TimeOnly? time = null, ReminderDays days = ReminderDays.All) =>
            Reminder.Create(ReminderId.New(), User, time ?? new TimeOnly(7, 30), Tehran, days, null, null, now);

        [Fact]
        public void Create_is_enabled_raises_event_and_is_due_at_the_next_local_time()
        {
            // Tehran is UTC+03:30: 07:30 local = 04:00 UTC. Now is 2026-12-24 03:00 UTC, so it is due the same day.
            var reminder = Daily(Utc(2026, 12, 24, 3, 0));

            Assert.True(reminder.IsEnabled);
            Assert.Equal(Utc(2026, 12, 24, 4, 0), reminder.NextDueUtc);
            Assert.IsType<ReminderCreated>(Assert.Single(reminder.DomainEvents));
        }

        [Fact]
        public void After_the_time_has_passed_the_next_day_is_used() =>
            Assert.Equal(Utc(2026, 12, 25, 4, 0), Daily(Utc(2026, 12, 24, 4, 0)).NextDueUtc);

        [Fact]
        public void Only_the_chosen_days_are_used()
        {
            // 2026-12-24 is a Thursday; only Saturday is chosen
            var reminder = Daily(Utc(2026, 12, 24, 3, 0), days: ReminderDays.Saturday);

            Assert.Equal(Utc(2026, 12, 26, 4, 0), reminder.NextDueUtc);
        }

        [Theory]
        [InlineData(ReminderDays.None)]
        [InlineData((ReminderDays)128)]
        public void Invalid_days_are_refused(ReminderDays days) =>
            Assert.Throws<ArgumentException>(() => Daily(Utc(2026, 12, 24, 3, 0), days: days));

        [Fact]
        public void Message_is_trimmed_and_limited()
        {
            var ok = Reminder.Create(ReminderId.New(), User, new TimeOnly(7, 0), Tehran, ReminderDays.All, null, "  read  ", Utc(2026, 12, 24, 3, 0));
            Assert.Equal("read", ok.Message);

            Assert.Throws<ArgumentException>(() =>
                Reminder.Create(ReminderId.New(), User, new TimeOnly(7, 0), Tehran, ReminderDays.All, null, new string('x', 201), Utc(2026, 12, 24, 3, 0)));
        }

        [Fact]
        public void Seconds_are_dropped() =>
            Assert.Equal(new TimeOnly(7, 30), Daily(Utc(2026, 12, 24, 3, 0), new TimeOnly(7, 30, 45)).TimeOfDay);

        [Fact]
        public void Disable_clears_the_next_time_and_enable_sets_it_again()
        {
            var reminder = Daily(Utc(2026, 12, 24, 3, 0));

            reminder.Disable();
            Assert.False(reminder.IsEnabled);
            Assert.Null(reminder.NextDueUtc);
            Assert.False(reminder.IsDue(Utc(2027, 1, 1, 0, 0)));

            reminder.Enable(Utc(2026, 12, 24, 5, 0));
            Assert.Equal(Utc(2026, 12, 25, 4, 0), reminder.NextDueUtc);
        }

        [Fact]
        public void Delivery_moves_to_the_next_time_after_now_even_when_late()
        {
            var reminder = Daily(Utc(2026, 12, 24, 3, 0));
            var late = Utc(2026, 12, 27, 10, 0); // the server was down for days

            Assert.True(reminder.IsDue(late));
            reminder.MarkDelivered(late);

            Assert.Equal(late, reminder.LastDeliveredAtUtc);
            Assert.Equal(Utc(2026, 12, 28, 4, 0), reminder.NextDueUtc);
            Assert.Contains(reminder.DomainEvents, e => e is NotificationDelivered);
            Assert.False(reminder.IsDue(late));
        }

        [Fact]
        public void A_reminder_that_is_not_due_cannot_be_delivered() =>
            Assert.Throws<InvalidOperationException>(() => Daily(Utc(2026, 12, 24, 3, 0)).MarkDelivered(Utc(2026, 12, 24, 3, 30)));

        [Fact]
        public void A_time_that_does_not_exist_fires_an_hour_later()
        {
            // Europe/London clocks go forward on 2026-03-29 at 01:00 UTC: 01:30 local does not exist, so it fires when the gap ends: 02:00 BST = 01:00 UTC
            var london = TimeZoneId.Create("Europe/London");
            var reminder = Reminder.Create(
                ReminderId.New(), User, new TimeOnly(1, 30), london, ReminderDays.All, null, null, Utc(2026, 3, 29, 0, 0));

            Assert.Equal(Utc(2026, 3, 29, 1, 0), reminder.NextDueUtc);
        }

        [Fact]
        public void Notification_for_a_reminder_keeps_its_text_and_can_be_read_once()
        {
            var plan = ReadingPlanId.New();
            var reminder = Reminder.Create(ReminderId.New(), User, new TimeOnly(7, 0), Tehran, ReminderDays.All, plan, "Read!", Utc(2026, 12, 24, 3, 0));
            var notification = Notification.ForReminder(NotificationId.New(), reminder, Utc(2026, 12, 25, 4, 0));

            Assert.Equal(User, notification.UserId);
            Assert.Equal(Notification.ReadingReminderKind, notification.Kind);
            Assert.Equal("Read!", notification.Message);
            Assert.Equal(plan, notification.ReadingPlanId);

            notification.MarkRead(Utc(2026, 12, 25, 5, 0));
            notification.MarkRead(Utc(2026, 12, 25, 6, 0));
            Assert.Equal(Utc(2026, 12, 25, 5, 0), notification.ReadAtUtc);
        }

        [Fact]
        public void Enabling_an_enabled_reminder_does_not_skip_a_due_time()
        {
            var reminder = Daily(Utc(2026, 12, 24, 3, 0));
            var due = reminder.NextDueUtc;

            reminder.Enable(Utc(2026, 12, 24, 5, 0)); // later than the due time

            Assert.Equal(due, reminder.NextDueUtc);
        }

        [Fact]
        public void Changing_only_the_message_keeps_the_waiting_time()
        {
            var reminder = Daily(Utc(2026, 12, 24, 3, 0));
            var due = reminder.NextDueUtc;

            reminder.Update(new TimeOnly(7, 30), Tehran, ReminderDays.All, null, "new text", Utc(2026, 12, 24, 5, 0));
            Assert.Equal(due, reminder.NextDueUtc);

            reminder.Update(new TimeOnly(8, 0), Tehran, ReminderDays.All, null, "new text", Utc(2026, 12, 24, 5, 0));
            Assert.Equal(Utc(2026, 12, 25, 4, 30), reminder.NextDueUtc);
        }
    }
}
