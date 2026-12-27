using Mahyar.Domain.Reminders;
using Mahyar.Domain.SharedKernel;

namespace Mahyar.Application.Reminders
{
    public sealed record ReminderDto(
        Guid Id, TimeOnly TimeOfDay, string TimeZone, IReadOnlyList<DayOfWeek> Days, Guid? ReadingPlanId, string? Message,
        bool IsEnabled, DateTime? NextDueUtc, DateTime? LastDeliveredAtUtc, DateTime CreatedAtUtc)
    {
        public static ReminderDto From(Reminder r) =>
            new(r.Id.Value, r.TimeOfDay, r.TimeZone.Value, ReminderDayList.ToList(r.Days), r.ReadingPlanId?.Value, r.Message,
                r.IsEnabled, r.NextDueUtc, r.LastDeliveredAtUtc, r.CreatedAtUtc);
    }

    public sealed record NotificationDto(
        Guid Id, string Kind, string? Message, Guid? ReminderId, Guid? ReadingPlanId, DateTime CreatedAtUtc, DateTime? ReadAtUtc)
    {
        public static NotificationDto From(Notification n) =>
            new(n.Id.Value, n.Kind, n.Message, n.ReminderId?.Value, n.ReadingPlanId?.Value, n.CreatedAtUtc, n.ReadAtUtc);
    }

    public sealed record UnreadCountDto(int Count);

    /// <summary>Converts between the days of the API (a list; empty means every day) and the flags of the domain.</summary>
    public static class ReminderDayList
    {
        private static readonly DayOfWeek[] Order =
        {
            DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday,
            DayOfWeek.Friday, DayOfWeek.Saturday, DayOfWeek.Sunday,
        };

        public static ReminderDays FromList(IReadOnlyCollection<DayOfWeek>? days)
        {
            if (days is null || days.Count == 0)
                return ReminderDays.All;

            var result = ReminderDays.None;
            foreach (var day in days)
            {
                if (!Enum.IsDefined(day))
                    throw new Common.ValidationException("reminder.invalid_days", "A day of the week is not valid.");

                result |= (ReminderDays)(1 << Array.IndexOf(Order, day));
            }

            return result;
        }

        public static IReadOnlyList<DayOfWeek> ToList(ReminderDays days) =>
            Order.Where((_, index) => days.HasFlag((ReminderDays)(1 << index))).ToList();
    }

    public interface IReminderRepository
    {
        Task<Reminder?> GetByIdAsync(ReminderId id, CancellationToken cancellationToken);

        Task<int> CountAsync(UserId userId, CancellationToken cancellationToken);

        /// <summary>Enabled reminders whose time has come, oldest first (tracked).</summary>
        Task<IReadOnlyList<Reminder>> ListDueAsync(DateTime nowUtc, int take, CancellationToken cancellationToken);

        void Add(Reminder reminder);

        void Remove(Reminder reminder);
    }

    public interface INotificationRepository
    {
        Task<Notification?> GetByIdAsync(NotificationId id, CancellationToken cancellationToken);

        void Add(Notification notification);

        /// <summary>Removes notifications created before the given time; returns how many.</summary>
        Task<int> DeleteOlderThanAsync(DateTime createdBeforeUtc, CancellationToken cancellationToken);
    }

    /// <summary>Read side of reminders and notifications. Every method is limited to one user.</summary>
    public interface IReminderQueries
    {
        Task<IReadOnlyList<ReminderDto>> ListRemindersAsync(UserId userId, CancellationToken cancellationToken);

        Task<IReadOnlyList<NotificationDto>> ListNotificationsAsync(
            UserId userId, bool unreadOnly, int skip, int take, CancellationToken cancellationToken);

        Task<int> CountUnreadAsync(UserId userId, CancellationToken cancellationToken);
    }
}
