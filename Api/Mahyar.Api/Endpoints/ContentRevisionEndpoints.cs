using System.Security.Claims;
using Mahyar.Api.Auth;
using Mahyar.Application.Common;
using Mahyar.Application.ContentRevisions;
using Mahyar.Domain.QuranContent;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;

namespace Mahyar.Api.Endpoints
{
    /// <summary>
    /// UC-52 Update Content: corrections of published translations and tafsirs. Administrators only; the reviewer
    /// is not the person who made the revision (OD5), and the old texts stay in the revision.
    /// </summary>
    public static class ContentRevisionEndpoints
    {
        public static void MapContentRevisionEndpoints(this IEndpointRouteBuilder app)
        {
            var admin = app.MapGroup("/api/v1/content/revisions").WithTags("Content").RequireAuthorization("ContentAdministrator");

            admin.WithMetadata(
                new ProducesResponseTypeAttribute(typeof(ProblemDetails), StatusCodes.Status400BadRequest),
                new ProducesResponseTypeAttribute(typeof(ProblemDetails), StatusCodes.Status403Forbidden),
                new ProducesResponseTypeAttribute(typeof(ProblemDetails), StatusCodes.Status404NotFound),
                new ProducesResponseTypeAttribute(typeof(ProblemDetails), StatusCodes.Status409Conflict));

            admin.MapGet("/", ListAsync).WithName("ListContentRevisions");
            admin.MapPost("/", CreateAsync).WithName("CreateContentRevision")
                .WithMetadata(new RequestSizeLimitAttribute(32 * 1024 * 1024))
                .Produces<ContentRevisionDetailDto>(StatusCodes.Status201Created);
            admin.MapGet("/{revisionId:guid}", ViewAsync).WithName("ViewContentRevision");
            admin.MapPost("/{revisionId:guid}/review", ReviewAsync).WithName("ReviewContentRevision");
            admin.MapPost("/{revisionId:guid}/apply", ApplyAsync).WithName("ApplyContentRevision");
        }

        private static async Task<Ok<ContentRevisionList>> ListAsync(
            ContentKind? kind, Guid? targetId,
            IQueryHandler<ListRevisionsQuery, ContentRevisionList> handler, CancellationToken cancellationToken) =>
            TypedResults.Ok(await handler.HandleAsync(new ListRevisionsQuery(kind, targetId), cancellationToken));

        private static async Task<Ok<ContentRevisionDetailDto>> ViewAsync(
            Guid revisionId,
            IQueryHandler<ViewRevisionQuery, ContentRevisionDetailDto> handler, CancellationToken cancellationToken) =>
            TypedResults.Ok(await handler.HandleAsync(new ViewRevisionQuery(revisionId), cancellationToken));

        private static async Task<IResult> CreateAsync(
            CreateContentRevisionRequest request,
            ClaimsPrincipal user,
            ICommandHandler<Uc52CreateRevisionCommand, ContentRevisionDetailDto> handler,
            CancellationToken cancellationToken)
        {
            var changes = (request.Changes ?? new List<ContentRevisionChange>())
                .Select(c => c is null ? null! : new ContentChangeDto(c.Surah, c.Verse, null, c.NewText))
                .ToList();

            var result = await handler.HandleAsync(
                new Uc52CreateRevisionCommand(user.GetUserId(), request.Kind, request.TargetId, request.Reason, changes),
                cancellationToken);

            return Results.Json(result, statusCode: StatusCodes.Status201Created);
        }

        private static async Task<Ok<ContentRevisionDto>> ReviewAsync(
            Guid revisionId,
            ReviewContentRevisionRequest request,
            ClaimsPrincipal user,
            ICommandHandler<Uc51ReviewRevisionCommand, ContentRevisionDto> handler,
            CancellationToken cancellationToken) =>
            TypedResults.Ok(await handler.HandleAsync(
                new Uc51ReviewRevisionCommand(user.GetUserId(), revisionId, request.Approve, request.Notes), cancellationToken));

        private static async Task<Ok<ContentRevisionDto>> ApplyAsync(
            Guid revisionId,
            ICommandHandler<Uc52ApplyRevisionCommand, ContentRevisionDto> handler,
            CancellationToken cancellationToken) =>
            TypedResults.Ok(await handler.HandleAsync(new Uc52ApplyRevisionCommand(revisionId), cancellationToken));
    }

    /// <summary>Kind is Translation or Tafsir; TargetId is the id of that published translation or tafsir.</summary>
    public sealed record CreateContentRevisionRequest(
        ContentKind Kind, Guid TargetId, string Reason, List<ContentRevisionChange> Changes);

    public sealed record ContentRevisionChange(int Surah, int Verse, string NewText);

    /// <summary>Notes are required when approve is false.</summary>
    public sealed record ReviewContentRevisionRequest(bool Approve, string? Notes);
}
