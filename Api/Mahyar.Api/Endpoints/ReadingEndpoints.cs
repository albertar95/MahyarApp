using RequiredAttribute = System.ComponentModel.DataAnnotations.RequiredAttribute;
using System.Security.Claims;
using Mahyar.Api.Auth;
using Mahyar.Application.Common;
using Mahyar.Application.Reading;
using Mahyar.Application.Reading.Uc21CreateReadingPlan;
using Mahyar.Application.Reading.Uc22UpdateReadingPlan;
using Mahyar.Application.Reading.Uc23StartReadingSession;
using Mahyar.Application.Reading.Uc24CompleteReadingSession;
using Mahyar.Application.Reading.Uc25ViewReadingProgress;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Mahyar.Api.Endpoints
{
    /// <summary>
    /// Endpoints of the Reading bounded context (UC-21 to UC-25). Authenticated by the default fallback policy.
    /// Thin: bind, take the caller's id from the token (never from the request), call one handler, map the result.
    /// </summary>
    public static class ReadingEndpoints
    {
        private const string Prefix = "/api/v1/reading";

        public static RouteGroupBuilder MapReadingEndpoints(this IEndpointRouteBuilder app)
        {
            var group = app.MapGroup(Prefix).WithTags("Reading");

            // UC-21 Create Reading Plan
            group.MapPost("/plans", CreatePlanAsync)
                .WithName("CreateReadingPlan");

            // UC-22 Update Reading Plan
            group.MapPut("/plans/{planId:guid}", UpdatePlanAsync)
                .WithName("UpdateReadingPlan");

            // UC-23 Start Reading Session
            group.MapPost("/sessions", StartSessionAsync)
                .WithName("StartReadingSession");

            // UC-24 Complete Reading Session
            group.MapPost("/sessions/{sessionId:guid}/complete", CompleteSessionAsync)
                .WithName("CompleteReadingSession");

            // UC-25 View Reading Progress
            group.MapGet("/progress", ViewProgressAsync)
                .WithName("ViewReadingProgress");

            return group;
        }

        // UC-21 Create Reading Plan
        private static async Task<Created<Uc21CreateReadingPlanResult>> CreatePlanAsync(
            CreateReadingPlanRequest request,
            ClaimsPrincipal user,
            ICommandHandler<Uc21CreateReadingPlanCommand, Uc21CreateReadingPlanResult> handler,
            CancellationToken cancellationToken)
        {
            // The start date has no default: a missing one is rejected rather than scheduled from year 1.
            if (request.StartDate is not { } startDate)
                throw new ValidationException("reading.start_date_required", "The start date is required.");

            var command = new Uc21CreateReadingPlanCommand(
                user.GetUserId(),
                request.FromSurah,
                request.FromVerse,
                request.ToSurah,
                request.ToVerse,
                request.Frequency ?? string.Empty,
                startDate,
                request.Deadline);

            var result = await handler.HandleAsync(command, cancellationToken);

            return TypedResults.Created($"{Prefix}/plans/{result.PlanId}", result);
        }

        // UC-22 Update Reading Plan
        private static async Task<Ok<Uc22UpdateReadingPlanResult>> UpdatePlanAsync(
            Guid planId,
            UpdateReadingPlanRequest request,
            ClaimsPrincipal user,
            ICommandHandler<Uc22UpdateReadingPlanCommand, Uc22UpdateReadingPlanResult> handler,
            CancellationToken cancellationToken)
        {
            var command = new Uc22UpdateReadingPlanCommand(
                user.GetUserId(),
                planId,
                request.FromSurah,
                request.FromVerse,
                request.ToSurah,
                request.ToVerse,
                request.Frequency ?? string.Empty,
                request.Deadline);

            var result = await handler.HandleAsync(command, cancellationToken);

            return TypedResults.Ok(result);
        }

        // UC-23 Start Reading Session. No Location header: the session has no GET endpoint yet.
        private static async Task<Created<Uc23StartReadingSessionResult>> StartSessionAsync(
            StartReadingSessionRequest? request,
            ClaimsPrincipal user,
            ICommandHandler<Uc23StartReadingSessionCommand, Uc23StartReadingSessionResult> handler,
            CancellationToken cancellationToken)
        {
            var command = new Uc23StartReadingSessionCommand(user.GetUserId(), request?.PlanId);

            var result = await handler.HandleAsync(command, cancellationToken);

            return TypedResults.Created((string?)null, result);
        }

        // UC-24 Complete Reading Session
        private static async Task<Ok<Uc24CompleteReadingSessionResult>> CompleteSessionAsync(
            Guid sessionId,
            CompleteReadingSessionRequest request,
            ClaimsPrincipal user,
            ICommandHandler<Uc24CompleteReadingSessionCommand, Uc24CompleteReadingSessionResult> handler,
            CancellationToken cancellationToken)
        {
            var command = new Uc24CompleteReadingSessionCommand(
                user.GetUserId(),
                sessionId,
                request.Surah,
                request.Verse);

            var result = await handler.HandleAsync(command, cancellationToken);

            return TypedResults.Ok(result);
        }

        // UC-25 View Reading Progress
        private static async Task<Ok<ReadingProgressDto>> ViewProgressAsync(
            Guid? planId,
            ClaimsPrincipal user,
            IQueryHandler<Uc25ViewReadingProgressQuery, ReadingProgressDto> handler,
            CancellationToken cancellationToken)
        {
            var query = new Uc25ViewReadingProgressQuery(user.GetUserId(), planId);

            var result = await handler.HandleAsync(query, cancellationToken);

            return TypedResults.Ok(result);
        }
    }

    /// <summary>Body of POST /api/v1/reading/plans (camelCase JSON). Frequency is parsed by the handler.</summary>
    public sealed record CreateReadingPlanRequest(
        int FromSurah,
        int FromVerse,
        int ToSurah,
        int ToVerse,
        string Frequency,
        [property: Required] DateOnly? StartDate,
        DateOnly? Deadline);

    /// <summary>Body of PUT /api/v1/reading/plans/{planId} (camelCase JSON).</summary>
    public sealed record UpdateReadingPlanRequest(
        int FromSurah,
        int FromVerse,
        int ToSurah,
        int ToVerse,
        string Frequency,
        DateOnly? Deadline);

    /// <summary>Optional body of POST /api/v1/reading/sessions (camelCase JSON).</summary>
    public sealed record StartReadingSessionRequest(Guid? PlanId);

    /// <summary>Body of POST /api/v1/reading/sessions/{sessionId}/complete (camelCase JSON): the last verse read.</summary>
    public sealed record CompleteReadingSessionRequest(int Surah, int Verse);
}
