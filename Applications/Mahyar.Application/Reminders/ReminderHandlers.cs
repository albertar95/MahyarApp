using Mahyar.Application.Common;
using Mahyar.Application.PersonalStudy;
using Mahyar.Application.Reading;
using Mahyar.Domain.Reminders;
using Mahyar.Domain.SharedKernel;

namespace Mahyar.Application.Reminders
{
    public static class ReminderLimits
    {
        public const int PerUser = 10;
    }

    /// <summary>The fields of a reminder that a user sets. Days empty = every day.</summary>
    public sealed record ReminderInput(
        TimeOnly TimeOfDay, string TimeZone, IReadOnlyList<DayOfWeek>? Days, Guid? ReadingPlanId, string? Message);

    internal static class ReminderRules
    {
        public static async Task<Reminder> RequireOwnAsync(
            IReminderRepository reminders, Guid userId, Guid reminderId, CancellationToken cancellationToken)
        {
            var reminder = await reminders.GetByIdAsync(ReminderId.From(reminderId), cancellationToken);

            // another user's reminder looks like a missing one
            return reminder is null || reminder.UserId != UserId.From(userId)
                ? throw new NotFoundException("reminder.not_found", "The reminder was not found.")
                : reminder;
        }

        public static async Task<ReadingPlanId?> CheckPlanAsync(
            IReadingPlanRepository plans, Guid userId, Guid? planId, CancellationToken cancellationToken)
        {
            if (planId is null)
                return null;

            var id = ReadingPlanId.From(planId.Value);
            var plan = await plans.GetByIdAsync(id, cancellationToken);
            if (plan is null || plan.UserId != UserId.From(userId))
                throw new NotFoundException("reading.plan_not_found", "The reading plan was not found.");

            return id;
        }

        // IANA names only (Asia/Tehran, UTC, Etc/GMT+5): the same on every host
        private static readonly System.Text.RegularExpressions.Regex IanaName =
            new(@"^[A-Za-z][A-Za-z0-9_+\-]*(/[A-Za-z0-9_+\-]+){0,2}$", System.Text.RegularExpressions.RegexOptions.Compiled);

        public static TimeZoneId Zone(string? value)
        {
            if (value is null || value.Length > 100 || !IanaName.IsMatch(value))
                throw new ValidationException("reminder.invalid_time_zone", "The time zone is not valid.");

            try
            {
                return TimeZoneId.Create(value);
            }
            catch (ArgumentException)
            {
                throw new ValidationException("reminder.invalid_time_zone", "The time zone is not valid.");
            }
        }
    }

    public sealed record Uc42CreateReminderCommand(Guid UserId, ReminderInput Input);

    /// <summary>UC-42 Create Reading Reminder.</summary>
    public sealed class Uc42CreateReminderHandler : ICommandHandler<Uc42CreateReminderCommand, ReminderDto>
    {
        private readonly IReminderRepository _reminders;
        private readonly IReadingPlanRepository _plans;
        private readonly IUnitOfWork _unitOfWork;
        private readonly TimeProvider _timeProvider;

        public Uc42CreateReminderHandler(
            IReminderRepository reminders, IReadingPlanRepository plans, IUnitOfWork unitOfWork, TimeProvider timeProvider)
        {
            _reminders = reminders;
            _plans = plans;
            _unitOfWork = unitOfWork;
            _timeProvider = timeProvider;
        }

        public async Task<ReminderDto> HandleAsync(Uc42CreateReminderCommand command, CancellationToken cancellationToken)
        {
            var userId = UserId.From(command.UserId);
            var input = command.Input ?? throw new ValidationException("reminder.invalid", "The reminder is missing.");

            // each rule failure throws before anything is added
            var zone = ReminderRules.Zone(input.TimeZone);
            var days = ReminderDayList.FromList(input.Days);
            var plan = await ReminderRules.CheckPlanAsync(_plans, command.UserId, input.ReadingPlanId, cancellationToken);

            if (await _reminders.CountAsync(userId, cancellationToken) >= ReminderLimits.PerUser)
                throw new ConflictException("reminder.limit_reached", $"A user can have at most {ReminderLimits.PerUser} reminders.");

            var reminder = Reminder.Create(
                ReminderId.New(), userId, input.TimeOfDay, zone, days, plan, input.Message, _timeProvider.GetUtcNow().UtcDateTime);

            _reminders.Add(reminder);
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            return ReminderDto.From(reminder);
        }
    }

    public sealed record UpdateReminderCommand(Guid UserId, Guid ReminderId, ReminderInput Input);

    public sealed class UpdateReminderHandler : ICommandHandler<UpdateReminderCommand, ReminderDto>
    {
        private readonly IReminderRepository _reminders;
        private readonly IReadingPlanRepository _plans;
        private readonly IUnitOfWork _unitOfWork;
        private readonly TimeProvider _timeProvider;

        public UpdateReminderHandler(
            IReminderRepository reminders, IReadingPlanRepository plans, IUnitOfWork unitOfWork, TimeProvider timeProvider)
        {
            _reminders = reminders;
            _plans = plans;
            _unitOfWork = unitOfWork;
            _timeProvider = timeProvider;
        }

        public async Task<ReminderDto> HandleAsync(UpdateReminderCommand command, CancellationToken cancellationToken)
        {
            var input = command.Input ?? throw new ValidationException("reminder.invalid", "The reminder is missing.");
            var reminder = await ReminderRules.RequireOwnAsync(_reminders, command.UserId, command.ReminderId, cancellationToken);

            var zone = ReminderRules.Zone(input.TimeZone);
            var days = ReminderDayList.FromList(input.Days);
            var plan = await ReminderRules.CheckPlanAsync(_plans, command.UserId, input.ReadingPlanId, cancellationToken);

            reminder.Update(input.TimeOfDay, zone, days, plan, input.Message, _timeProvider.GetUtcNow().UtcDateTime);
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            return ReminderDto.From(reminder);
        }
    }

    public sealed record SetReminderEnabledCommand(Guid UserId, Guid ReminderId, bool Enabled);

    /// <summary>UC-42: the user can disable reminders (and enable them again).</summary>
    public sealed class SetReminderEnabledHandler : ICommandHandler<SetReminderEnabledCommand, ReminderDto>
    {
        private readonly IReminderRepository _reminders;
        private readonly IUnitOfWork _unitOfWork;
        private readonly TimeProvider _timeProvider;

        public SetReminderEnabledHandler(IReminderRepository reminders, IUnitOfWork unitOfWork, TimeProvider timeProvider)
        {
            _reminders = reminders;
            _unitOfWork = unitOfWork;
            _timeProvider = timeProvider;
        }

        public async Task<ReminderDto> HandleAsync(SetReminderEnabledCommand command, CancellationToken cancellationToken)
        {
            var reminder = await ReminderRules.RequireOwnAsync(_reminders, command.UserId, command.ReminderId, cancellationToken);

            if (command.Enabled)
                reminder.Enable(_timeProvider.GetUtcNow().UtcDateTime);
            else
                reminder.Disable();

            await _unitOfWork.SaveChangesAsync(cancellationToken);

            return ReminderDto.From(reminder);
        }
    }

    public sealed record DeleteReminderCommand(Guid UserId, Guid ReminderId);

    public sealed class DeleteReminderHandler : ICommandHandler<DeleteReminderCommand, bool>
    {
        private readonly IReminderRepository _reminders;
        private readonly IUnitOfWork _unitOfWork;

        public DeleteReminderHandler(IReminderRepository reminders, IUnitOfWork unitOfWork)
        {
            _reminders = reminders;
            _unitOfWork = unitOfWork;
        }

        public async Task<bool> HandleAsync(DeleteReminderCommand command, CancellationToken cancellationToken)
        {
            var reminder = await ReminderRules.RequireOwnAsync(_reminders, command.UserId, command.ReminderId, cancellationToken);

            _reminders.Remove(reminder);
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            return true;
        }
    }

    public sealed record MarkNotificationReadCommand(Guid UserId, Guid NotificationId);

    public sealed class MarkNotificationReadHandler : ICommandHandler<MarkNotificationReadCommand, NotificationDto>
    {
        private readonly INotificationRepository _notifications;
        private readonly IUnitOfWork _unitOfWork;
        private readonly TimeProvider _timeProvider;

        public MarkNotificationReadHandler(INotificationRepository notifications, IUnitOfWork unitOfWork, TimeProvider timeProvider)
        {
            _notifications = notifications;
            _unitOfWork = unitOfWork;
            _timeProvider = timeProvider;
        }

        public async Task<NotificationDto> HandleAsync(MarkNotificationReadCommand command, CancellationToken cancellationToken)
        {
            var notification = await _notifications.GetByIdAsync(NotificationId.From(command.NotificationId), cancellationToken);
            if (notification is null || notification.UserId != UserId.From(command.UserId))
                throw new NotFoundException("notification.not_found", "The notification was not found.");

            notification.MarkRead(_timeProvider.GetUtcNow().UtcDateTime);
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            return NotificationDto.From(notification);
        }
    }

    public sealed record ListRemindersQuery(Guid UserId);

    public sealed record ListNotificationsQuery(Guid UserId, bool UnreadOnly, int? Limit, string? Cursor);

    public sealed record CountUnreadQuery(Guid UserId);

    public sealed class ReminderReadHandlers :
        IQueryHandler<ListRemindersQuery, ItemList<ReminderDto>>,
        IQueryHandler<ListNotificationsQuery, ItemList<NotificationDto>>,
        IQueryHandler<CountUnreadQuery, UnreadCountDto>
    {
        private readonly IReminderQueries _queries;

        public ReminderReadHandlers(IReminderQueries queries)
        {
            _queries = queries;
        }

        public async Task<ItemList<ReminderDto>> HandleAsync(ListRemindersQuery query, CancellationToken cancellationToken) =>
            new(await _queries.ListRemindersAsync(UserId.From(query.UserId), cancellationToken), null);

        public async Task<ItemList<NotificationDto>> HandleAsync(ListNotificationsQuery query, CancellationToken cancellationToken)
        {
            var (skip, take) = Paging.Read(query.Limit, query.Cursor);
            var items = await _queries.ListNotificationsAsync(
                UserId.From(query.UserId), query.UnreadOnly, skip, take + 1, cancellationToken);

            return Paging.Page(items, skip, take);
        }

        public async Task<UnreadCountDto> HandleAsync(CountUnreadQuery query, CancellationToken cancellationToken) =>
            new(await _queries.CountUnreadAsync(UserId.From(query.UserId), cancellationToken));
    }

    /// <summary>
    /// UC-43 Deliver Reminder. Called by the background service: every due reminder gets an in-app notification
    /// and moves to its next time, saved together. A failure for one reminder does not stop the others.
    /// </summary>
    public sealed class ReminderDeliveryService
    {
        public const int BatchSize = 200;

        /// <summary>Notifications are kept this long.</summary>
        public static readonly TimeSpan NotificationRetention = TimeSpan.FromDays(60);

        private readonly IReminderRepository _reminders;
        private readonly INotificationRepository _notifications;
        private readonly IUnitOfWork _unitOfWork;
        private readonly TimeProvider _timeProvider;

        public ReminderDeliveryService(
            IReminderRepository reminders, INotificationRepository notifications, IUnitOfWork unitOfWork, TimeProvider timeProvider)
        {
            _reminders = reminders;
            _notifications = notifications;
            _unitOfWork = unitOfWork;
            _timeProvider = timeProvider;
        }

        /// <summary>
        /// Delivers what is due now; returns the number delivered. A conflict (another instance, or the user changed
        /// the reminder) starts the batch again from a fresh read; a reminder that cannot be delivered is disabled, so
        /// that it cannot block the others. Repeat while a full batch was found.
        /// </summary>
        public async Task<int> DeliverDueAsync(CancellationToken cancellationToken)
        {
            var delivered = 0;

            for (var round = 0; round < 5; round++)
            {
                var now = _timeProvider.GetUtcNow().UtcDateTime;
                var due = await _reminders.ListDueAsync(now, BatchSize, cancellationToken);
                var restart = false;

                foreach (var reminder in due)
                {
                    var id = reminder.Id;
                    try
                    {
                        _notifications.Add(Notification.ForReminder(NotificationId.New(), reminder, now));
                        reminder.MarkDelivered(now);
                        await _unitOfWork.SaveChangesAsync(cancellationToken);
                        delivered++;
                    }
                    catch (ConflictException)
                    {
                        // forgetting the changes also forgets the rest of the batch: read it again
                        _unitOfWork.DiscardChanges();
                        restart = true;
                        break;
                    }
                    catch (Exception exception) when (exception is not OperationCanceledException)
                    {
                        _unitOfWork.DiscardChanges();
                        await QuarantineAsync(id, cancellationToken);
                        restart = true;
                        break;
                    }
                }

                if (!restart)
                    break;
            }

            return delivered;
        }

        private async Task QuarantineAsync(ReminderId id, CancellationToken cancellationToken)
        {
            try
            {
                var reminder = await _reminders.GetByIdAsync(id, cancellationToken);
                if (reminder is null)
                    return;

                reminder.Disable();
                await _unitOfWork.SaveChangesAsync(cancellationToken);
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                _unitOfWork.DiscardChanges();
            }
        }

        /// <summary>Removes old notifications, so the table does not grow without end.</summary>
        public Task<int> RemoveOldNotificationsAsync(CancellationToken cancellationToken) =>
            _notifications.DeleteOlderThanAsync(_timeProvider.GetUtcNow().UtcDateTime - NotificationRetention, cancellationToken);
    }
}
