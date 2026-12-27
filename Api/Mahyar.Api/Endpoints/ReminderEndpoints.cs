using System.Security.Claims;
using Mahyar.Api.Auth;
using Mahyar.Application.Common;
using Mahyar.Application.PersonalStudy;
using Mahyar.Application.Reminders;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;

namespace Mahyar.Api.Endpoints
{
    /// <summary>
    /// UC-42 reading reminders and the in-app notifications that UC-43 delivers. Authenticated; the user id always
    /// comes from the token.
    /// </summary>
    public static class ReminderEndpoints
    {
        public static void MapReminderEndpoints(this IEndpointRouteBuilder app)
        {
            var reminders = app.MapGroup("/api/v1/reminders").WithTags("Reminders");
            reminders.WithMetadata(
                new ProducesResponseTypeAttribute(typeof(ProblemDetails), StatusCodes.Status400BadRequest),
                new ProducesResponseTypeAttribute(typeof(ProblemDetails), StatusCodes.Status404NotFound),
                new ProducesResponseTypeAttribute(typeof(ProblemDetails), StatusCodes.Status409Conflict));

            reminders.MapGet("/", ListRemindersAsync).WithName("ListReminders");
            reminders.MapPost("/", CreateReminderAsync).WithName("CreateReminder").Produces<ReminderDto>(StatusCodes.Status201Created);
            reminders.MapPut("/{reminderId:guid}", UpdateReminderAsync).WithName("UpdateReminder");
            reminders.MapPost("/{reminderId:guid}/enable", EnableAsync).WithName("EnableReminder");
            reminders.MapPost("/{reminderId:guid}/disable", DisableAsync).WithName("DisableReminder");
            reminders.MapDelete("/{reminderId:guid}", DeleteReminderAsync).WithName("DeleteReminder");

            var notifications = app.MapGroup("/api/v1/notifications").WithTags("Reminders");
            notifications.WithMetadata(
                new ProducesResponseTypeAttribute(typeof(ProblemDetails), StatusCodes.Status400BadRequest),
                new ProducesResponseTypeAttribute(typeof(ProblemDetails), StatusCodes.Status404NotFound));

            notifications.MapGet("/", ListNotificationsAsync).WithName("ListNotifications");
            notifications.MapGet("/unread-count", CountUnreadAsync).WithName("CountUnreadNotifications");
            notifications.MapPost("/{notificationId:guid}/read", MarkReadAsync).WithName("MarkNotificationRead");
        }

        private static async Task<Ok<ItemList<ReminderDto>>> ListRemindersAsync(
            ClaimsPrincipal user, IQueryHandler<ListRemindersQuery, ItemList<ReminderDto>> handler, CancellationToken cancellationToken) =>
            TypedResults.Ok(await handler.HandleAsync(new ListRemindersQuery(user.GetUserId()), cancellationToken));

        private static async Task<IResult> CreateReminderAsync(
            ReminderRequest request, ClaimsPrincipal user,
            ICommandHandler<Uc42CreateReminderCommand, ReminderDto> handler, CancellationToken cancellationToken)
        {
            var result = await handler.HandleAsync(new Uc42CreateReminderCommand(user.GetUserId(), request.ToInput()), cancellationToken);

            return Results.Json(result, statusCode: StatusCodes.Status201Created);
        }

        private static async Task<Ok<ReminderDto>> UpdateReminderAsync(
            Guid reminderId, ReminderRequest request, ClaimsPrincipal user,
            ICommandHandler<UpdateReminderCommand, ReminderDto> handler, CancellationToken cancellationToken) =>
            TypedResults.Ok(await handler.HandleAsync(new UpdateReminderCommand(user.GetUserId(), reminderId, request.ToInput()), cancellationToken));

        private static async Task<Ok<ReminderDto>> EnableAsync(
            Guid reminderId, ClaimsPrincipal user,
            ICommandHandler<SetReminderEnabledCommand, ReminderDto> handler, CancellationToken cancellationToken) =>
            TypedResults.Ok(await handler.HandleAsync(new SetReminderEnabledCommand(user.GetUserId(), reminderId, true), cancellationToken));

        private static async Task<Ok<ReminderDto>> DisableAsync(
            Guid reminderId, ClaimsPrincipal user,
            ICommandHandler<SetReminderEnabledCommand, ReminderDto> handler, CancellationToken cancellationToken) =>
            TypedResults.Ok(await handler.HandleAsync(new SetReminderEnabledCommand(user.GetUserId(), reminderId, false), cancellationToken));

        private static async Task<NoContent> DeleteReminderAsync(
            Guid reminderId, ClaimsPrincipal user,
            ICommandHandler<DeleteReminderCommand, bool> handler, CancellationToken cancellationToken)
        {
            await handler.HandleAsync(new DeleteReminderCommand(user.GetUserId(), reminderId), cancellationToken);

            return TypedResults.NoContent();
        }

        /// <summary>unreadOnly shows only notifications that were not read yet; newest first.</summary>
        private static async Task<Ok<ItemList<NotificationDto>>> ListNotificationsAsync(
            ClaimsPrincipal user, IQueryHandler<ListNotificationsQuery, ItemList<NotificationDto>> handler,
            CancellationToken cancellationToken, bool unreadOnly = false, int? limit = null, string? cursor = null) =>
            TypedResults.Ok(await handler.HandleAsync(new ListNotificationsQuery(user.GetUserId(), unreadOnly, limit, cursor), cancellationToken));

        private static async Task<Ok<UnreadCountDto>> CountUnreadAsync(
            ClaimsPrincipal user, IQueryHandler<CountUnreadQuery, UnreadCountDto> handler, CancellationToken cancellationToken) =>
            TypedResults.Ok(await handler.HandleAsync(new CountUnreadQuery(user.GetUserId()), cancellationToken));

        private static async Task<Ok<NotificationDto>> MarkReadAsync(
            Guid notificationId, ClaimsPrincipal user,
            ICommandHandler<MarkNotificationReadCommand, NotificationDto> handler, CancellationToken cancellationToken) =>
            TypedResults.Ok(await handler.HandleAsync(new MarkNotificationReadCommand(user.GetUserId(), notificationId), cancellationToken));
    }

    /// <summary>
    /// timeOfDay is local time, for example "07:30:00"; timeZone is an IANA name such as "Asia/Tehran"; days is a
    /// list of day names, and an empty list means every day.
    /// </summary>
    public sealed record ReminderRequest(
        TimeOnly TimeOfDay, string TimeZone, List<DayOfWeek>? Days, Guid? ReadingPlanId, string? Message)
    {
        public ReminderInput ToInput() => new(TimeOfDay, TimeZone, Days, ReadingPlanId, Message);
    }
}
