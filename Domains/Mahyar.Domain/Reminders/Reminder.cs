using System;
using Mahyar.Domain.Common;
using Mahyar.Domain.Reminders.Events;
using Mahyar.Domain.SharedKernel;

namespace Mahyar.Domain.Reminders
{
    public readonly record struct ReminderId(Guid Value)
    {
        public static ReminderId New() => new(Guid.NewGuid());

        public static ReminderId From(Guid value)
        {
            if (value == Guid.Empty)
                throw new ArgumentException("ReminderId cannot be empty.", nameof(value));

            return new ReminderId(value);
        }

        public override string ToString() => Value.ToString();
    }

    /// <summary>The days of the week a reminder fires on. All = every day.</summary>
    [Flags]
    public enum ReminderDays : byte
    {
        None = 0,
        Monday = 1,
        Tuesday = 2,
        Wednesday = 4,
        Thursday = 8,
        Friday = 16,
        Saturday = 32,
        Sunday = 64,
        All = 127,
    }

    /// <summary>
    /// UC-42/UC-43 — a reading reminder: a time of day in the user's time zone on the chosen days, optionally tied
    /// to a reading plan. The reminder knows when it is due next; delivering it (UC-43) moves that time forward.
    /// </summary>
    public sealed class Reminder : AggregateRoot<ReminderId>
    {
        public const int MaxMessageLength = 200;

        public UserId UserId { get; private set; }
        public TimeOnly TimeOfDay { get; private set; }
        public TimeZoneId TimeZone { get; private set; }
        public ReminderDays Days { get; private set; }
        public ReadingPlanId? ReadingPlanId { get; private set; }
        public string? Message { get; private set; }
        public bool IsEnabled { get; private set; }

        /// <summary>When the reminder fires next (UTC); null while it is disabled.</summary>
        public DateTime? NextDueUtc { get; private set; }

        public DateTime? LastDeliveredAtUtc { get; private set; }
        public DateTime CreatedAtUtc { get; private set; }

        // EF Core materialisation only.
        private Reminder()
            : base(default)
        {
            TimeZone = null!;
        }

        private Reminder(ReminderId id, UserId userId, DateTime createdAtUtc)
            : base(id)
        {
            UserId = userId;
            TimeZone = null!;
            CreatedAtUtc = createdAtUtc;
        }

        /// <summary>UC-42 — Create Reading Reminder. The time must be valid and at least one day chosen.</summary>
        public static Reminder Create(
            ReminderId id, UserId userId, TimeOnly timeOfDay, TimeZoneId timeZone, ReminderDays days,
            ReadingPlanId? readingPlanId, string? message, DateTime nowUtc)
        {
            var reminder = new Reminder(id, userId, nowUtc);
            reminder.Set(timeOfDay, timeZone, days, readingPlanId, message);
            reminder.IsEnabled = true;
            reminder.NextDueUtc = reminder.ComputeNextDue(nowUtc);

            reminder.RaiseDomainEvent(new ReminderCreated(id, userId));

            return reminder;
        }

        public void Update(
            TimeOnly timeOfDay, TimeZoneId timeZone, ReminderDays days, ReadingPlanId? readingPlanId, string? message, DateTime nowUtc)
        {
            Set(timeOfDay, timeZone, days, readingPlanId, message);

            if (IsEnabled)
                NextDueUtc = ComputeNextDue(nowUtc);
        }

        /// <summary>The user must be able to disable reminders (UC-42).</summary>
        public void Disable()
        {
            IsEnabled = false;
            NextDueUtc = null;
        }

        public void Enable(DateTime nowUtc)
        {
            IsEnabled = true;
            NextDueUtc = ComputeNextDue(nowUtc);
        }

        public bool IsDue(DateTime nowUtc) => IsEnabled && NextDueUtc is { } due && due <= nowUtc;

        /// <summary>
        /// UC-43 — records a delivery and moves the reminder to its next time. A reminder that was late (for example
        /// after downtime) is delivered once; the next time is always after now.
        /// </summary>
        public void MarkDelivered(DateTime nowUtc)
        {
            if (!IsDue(nowUtc))
                throw new InvalidOperationException("The reminder is not due.");

            LastDeliveredAtUtc = nowUtc;
            NextDueUtc = ComputeNextDue(nowUtc);

            RaiseDomainEvent(new NotificationDelivered(Id, UserId, nowUtc));
        }

        /// <summary>The first chosen day/time strictly after the given instant.</summary>
        public DateTime ComputeNextDue(DateTime afterUtc)
        {
            var zone = TimeZoneInfo.FindSystemTimeZoneById(TimeZone.Value);
            var local = TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(afterUtc, DateTimeKind.Utc), zone);

            for (var offset = 0; offset <= 8; offset++)
            {
                var date = DateOnly.FromDateTime(local).AddDays(offset);
                if (!Days.HasFlag(Flag(date.DayOfWeek)))
                    continue;

                var candidate = date.ToDateTime(TimeOfDay, DateTimeKind.Unspecified);

                // a time that does not exist (clock moves forward) fires one hour later
                if (zone.IsInvalidTime(candidate))
                    candidate = candidate.AddHours(1);

                var utc = TimeZoneInfo.ConvertTimeToUtc(candidate, zone);
                if (utc > afterUtc)
                    return DateTime.SpecifyKind(utc, DateTimeKind.Utc);
            }

            // unreachable while at least one day is chosen
            throw new InvalidOperationException("No next time was found.");
        }

        private void Set(TimeOnly timeOfDay, TimeZoneId timeZone, ReminderDays days, ReadingPlanId? readingPlanId, string? message)
        {
            ArgumentNullException.ThrowIfNull(timeZone);

            if (days == ReminderDays.None || (days & ~ReminderDays.All) != 0)
                throw new ArgumentException("Choose at least one day of the week.", nameof(days));

            if (message is not null && message.Trim().Length > MaxMessageLength)
                throw new ArgumentException($"The message can have at most {MaxMessageLength} characters.", nameof(message));

            // seconds are not kept: a reminder is set to the minute
            TimeOfDay = new TimeOnly(timeOfDay.Hour, timeOfDay.Minute);
            TimeZone = timeZone;
            Days = days;
            ReadingPlanId = readingPlanId;
            Message = string.IsNullOrWhiteSpace(message) ? null : message.Trim();
        }

        private static ReminderDays Flag(DayOfWeek day) => day switch
        {
            DayOfWeek.Monday => ReminderDays.Monday,
            DayOfWeek.Tuesday => ReminderDays.Tuesday,
            DayOfWeek.Wednesday => ReminderDays.Wednesday,
            DayOfWeek.Thursday => ReminderDays.Thursday,
            DayOfWeek.Friday => ReminderDays.Friday,
            DayOfWeek.Saturday => ReminderDays.Saturday,
            _ => ReminderDays.Sunday,
        };
    }
}
