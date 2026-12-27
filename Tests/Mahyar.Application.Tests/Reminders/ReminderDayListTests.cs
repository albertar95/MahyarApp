using Mahyar.Application.Common;
using Mahyar.Application.Reminders;
using Mahyar.Domain.Reminders;
using Xunit;

namespace Mahyar.Application.Tests.Reminders
{
    public class ReminderDayListTests
    {
        [Fact]
        public void Days_survive_the_round_trip_to_a_list()
        {
            var flags = ReminderDayList.FromList(new[] { DayOfWeek.Saturday, DayOfWeek.Monday });

            Assert.Equal(ReminderDays.Monday | ReminderDays.Saturday, flags);
            Assert.Equal(new[] { DayOfWeek.Monday, DayOfWeek.Saturday }, ReminderDayList.ToList(flags));
        }

        [Fact]
        public void An_empty_list_means_every_day()
        {
            Assert.Equal(ReminderDays.All, ReminderDayList.FromList(Array.Empty<DayOfWeek>()));
            Assert.Equal(ReminderDays.All, ReminderDayList.FromList(null));
            Assert.Equal(7, ReminderDayList.ToList(ReminderDays.All).Count);
        }

        [Fact]
        public void An_unknown_day_is_refused() =>
            Assert.Throws<ValidationException>(() => ReminderDayList.FromList(new[] { (DayOfWeek)9 }));
    }
}
