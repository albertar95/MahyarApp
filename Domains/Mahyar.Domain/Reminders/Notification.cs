using System;
using Mahyar.Domain.Common;
using Mahyar.Domain.SharedKernel;

namespace Mahyar.Domain.Reminders
{
    public readonly record struct NotificationId(Guid Value)
    {
        public static NotificationId New() => new(Guid.NewGuid());

        public static NotificationId From(Guid value)
        {
            if (value == Guid.Empty)
                throw new ArgumentException("NotificationId cannot be empty.", nameof(value));

            return new NotificationId(value);
        }

        public override string ToString() => Value.ToString();
    }

    /// <summary>
    /// UC-43 — an in-app notification of a user. The client shows it (and may turn it into a push message later).
    /// Kind is a code the client translates; Message is the text the user wrote for the reminder, if any.
    /// </summary>
    public sealed class Notification : AggregateRoot<NotificationId>
    {
        public const string ReadingReminderKind = "reading_reminder";

        public UserId UserId { get; private set; }
        public string Kind { get; private set; }
        public string? Message { get; private set; }
        public ReminderId? ReminderId { get; private set; }
        public ReadingPlanId? ReadingPlanId { get; private set; }
        public DateTime CreatedAtUtc { get; private set; }
        public DateTime? ReadAtUtc { get; private set; }

        // EF Core materialisation only.
        private Notification()
            : base(default)
        {
            Kind = null!;
        }

        private Notification(
            NotificationId id, UserId userId, string kind, string? message, ReminderId? reminderId,
            ReadingPlanId? readingPlanId, DateTime createdAtUtc)
            : base(id)
        {
            UserId = userId;
            Kind = kind;
            Message = message;
            ReminderId = reminderId;
            ReadingPlanId = readingPlanId;
            CreatedAtUtc = createdAtUtc;
        }

        public static Notification ForReminder(NotificationId id, Reminder reminder, DateTime createdAtUtc) =>
            new(id, reminder.UserId, ReadingReminderKind, reminder.Message, reminder.Id, reminder.ReadingPlanId, createdAtUtc);

        /// <summary>Reading it twice keeps the first time.</summary>
        public void MarkRead(DateTime readAtUtc) => ReadAtUtc ??= readAtUtc;
    }
}
