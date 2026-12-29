using System;
using Mahyar.Domain.Common;
using Mahyar.Domain.SharedKernel;

namespace Mahyar.Domain.Reminders.Events
{
    // UC-42 Create Reading Reminder
    public sealed record ReminderCreated(ReminderId ReminderId, UserId UserId) : DomainEvent;

    // UC-43 Deliver Reminder
    public sealed record NotificationDelivered(ReminderId ReminderId, UserId UserId, DateTime DeliveredAtUtc) : DomainEvent;
}
