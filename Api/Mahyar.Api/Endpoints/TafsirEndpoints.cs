using System.Security.Claims;
using Mahyar.Api.Auth;
using Mahyar.Application.Common;
using Mahyar.Application.Tafsirs;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;

namespace Mahyar.Api.Endpoints
{
    /// <summary>
    /// Tafsirs: reading is anonymous like the rest of the Quran (UC-08, UC-36); importing, reviewing and
    /// publishing need the ContentAdministrator role (UC-50, UC-51; OD5: the reviewer is not the submitter).
    /// </summary>
    public static class TafsirEndpoints
    {
        // a tafsir is a few MB, the largest ones tens of MB
        private const long MaxImportBytes = 32 * 1024 * 1024;

        public static void MapTafsirEndpoints(this IEndpointRouteBuilder app)
        {
            var reader = app.MapGroup("/api/v1/tafsirs").WithTags("Tafsirs").AllowAnonymous();

            reader.MapGet("/", ListPublishedAsync).WithName("ListTafsirs");
            reader.MapGet("/{tafsirId:guid}/surahs/{surah:int}", ViewSurahAsync).WithName("ViewTafsirSurah");
            reader.MapGet("/{tafsirId:guid}/surahs/{surah:int}/verses/{verse:int}", ViewVerseAsync).WithName("ViewTafsirVerse");

            var admin = app.MapGroup("/api/v1/content/tafsirs").WithTags("Content").RequireAuthorization("ContentAdministrator");

            // the error answers the handlers can give (ADR-003)
            reader.WithMetadata(new ProducesResponseTypeAttribute(typeof(ProblemDetails), StatusCodes.Status404NotFound));
            admin.WithMetadata(
                new ProducesResponseTypeAttribute(typeof(ProblemDetails), StatusCodes.Status400BadRequest),
                new ProducesResponseTypeAttribute(typeof(ProblemDetails), StatusCodes.Status403Forbidden),
                new ProducesResponseTypeAttribute(typeof(ProblemDetails), StatusCodes.Status404NotFound),
                new ProducesResponseTypeAttribute(typeof(ProblemDetails), StatusCodes.Status409Conflict));

            admin.MapGet("/", ListAllAsync).WithName("ListAllTafsirs");
            admin.MapPost("/import", ImportAsync).WithName("ImportTafsir")
                .WithMetadata(new RequestSizeLimitAttribute(MaxImportBytes))
                .Produces<TafsirAdminDto>(StatusCodes.Status201Created);
            admin.MapPost("/{tafsirId:guid}/review", ReviewAsync).WithName("ReviewTafsir");
            admin.MapPost("/{tafsirId:guid}/publish", PublishAsync).WithName("PublishTafsir");
        }

        private static async Task<Ok<TafsirList<TafsirInfoDto>>> ListPublishedAsync(
            IQueryHandler<ListPublishedTafsirsQuery, TafsirList<TafsirInfoDto>> handler,
            CancellationToken cancellationToken) =>
            TypedResults.Ok(await handler.HandleAsync(new ListPublishedTafsirsQuery(), cancellationToken));

        private static async Task<Ok<TafsirSurahResult>> ViewSurahAsync(
            Guid tafsirId,
            int surah,
            IQueryHandler<ViewTafsirSurahQuery, TafsirSurahResult> handler,
            CancellationToken cancellationToken) =>
            TypedResults.Ok(await handler.HandleAsync(new ViewTafsirSurahQuery(tafsirId, surah), cancellationToken));

        private static async Task<Ok<TafsirVerseResult>> ViewVerseAsync(
            Guid tafsirId,
            int surah,
            int verse,
            IQueryHandler<ViewTafsirVerseQuery, TafsirVerseResult> handler,
            CancellationToken cancellationToken) =>
            TypedResults.Ok(await handler.HandleAsync(new ViewTafsirVerseQuery(tafsirId, surah, verse), cancellationToken));

        private static async Task<Ok<TafsirList<TafsirAdminDto>>> ListAllAsync(
            IQueryHandler<ListAllTafsirsQuery, TafsirList<TafsirAdminDto>> handler,
            CancellationToken cancellationToken) =>
            TypedResults.Ok(await handler.HandleAsync(new ListAllTafsirsQuery(), cancellationToken));

        private static async Task<IResult> ImportAsync(
            ImportTafsirRequest request,
            ClaimsPrincipal user,
            ICommandHandler<ImportTafsirCommand, TafsirAdminDto> handler,
            CancellationToken cancellationToken)
        {
            var command = new ImportTafsirCommand(
                user.GetUserId(), request.Language, request.Name, request.Author, request.SourceName, request.SourceUrl,
                request.Version, (request.Verses ?? new List<ImportTafsirVerse>()).Select(v => v is null ? null! : new TafsirTextDto(v.Surah, v.Verse, v.Text)).ToList());

            var result = await handler.HandleAsync(command, cancellationToken);

            return Results.Json(result, statusCode: StatusCodes.Status201Created);
        }

        private static async Task<Ok<TafsirAdminDto>> ReviewAsync(
            Guid tafsirId,
            ReviewTafsirRequest request,
            ClaimsPrincipal user,
            ICommandHandler<Uc51ReviewTafsirCommand, TafsirAdminDto> handler,
            CancellationToken cancellationToken) =>
            TypedResults.Ok(await handler.HandleAsync(
                new Uc51ReviewTafsirCommand(user.GetUserId(), tafsirId, request.Approve, request.Notes), cancellationToken));

        private static async Task<Ok<TafsirAdminDto>> PublishAsync(
            Guid tafsirId,
            ICommandHandler<Uc50PublishTafsirCommand, TafsirAdminDto> handler,
            CancellationToken cancellationToken) =>
            TypedResults.Ok(await handler.HandleAsync(new Uc50PublishTafsirCommand(tafsirId), cancellationToken));
    }

    /// <summary>The tafsir: the verses it covers, with the texts exactly as published by the source.</summary>
    public sealed record ImportTafsirRequest(
        string Language,
        string Name,
        string Author,
        string SourceName,
        string SourceUrl,
        string Version,
        List<ImportTafsirVerse> Verses);

    public sealed record ImportTafsirVerse(int Surah, int Verse, string Text);

    /// <summary>Notes are required when approve is false.</summary>
    public sealed record ReviewTafsirRequest(bool Approve, string? Notes);
}
