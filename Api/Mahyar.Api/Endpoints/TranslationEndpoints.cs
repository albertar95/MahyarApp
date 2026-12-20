using System.Security.Claims;
using Mahyar.Api.Auth;
using Mahyar.Application.Common;
using Mahyar.Application.Translations;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;

namespace Mahyar.Api.Endpoints
{
    /// <summary>
    /// Translations: reading is anonymous like the rest of the Quran (UC-08, UC-36); importing, reviewing and
    /// publishing need the ContentAdministrator role (UC-49, UC-51; OD5: the reviewer is not the submitter).
    /// </summary>
    public static class TranslationEndpoints
    {
        // a whole translation is about 2 MB
        private const long MaxImportBytes = 16 * 1024 * 1024;

        public static void MapTranslationEndpoints(this IEndpointRouteBuilder app)
        {
            var reader = app.MapGroup("/api/v1/translations").WithTags("Translations").AllowAnonymous();

            reader.MapGet("/", ListPublishedAsync).WithName("ListTranslations");
            reader.MapGet("/{translationId:guid}/surahs/{surah:int}", ViewSurahAsync).WithName("ViewTranslationSurah");
            reader.MapGet("/{translationId:guid}/surahs/{surah:int}/verses/{verse:int}", ViewVerseAsync).WithName("ViewTranslationVerse");

            var admin = app.MapGroup("/api/v1/content/translations").WithTags("Content").RequireAuthorization("ContentAdministrator");

            // the error answers the handlers can give (ADR-003)
            reader.WithMetadata(new ProducesResponseTypeAttribute(typeof(ProblemDetails), StatusCodes.Status404NotFound));
            admin.WithMetadata(
                new ProducesResponseTypeAttribute(typeof(ProblemDetails), StatusCodes.Status400BadRequest),
                new ProducesResponseTypeAttribute(typeof(ProblemDetails), StatusCodes.Status403Forbidden),
                new ProducesResponseTypeAttribute(typeof(ProblemDetails), StatusCodes.Status404NotFound),
                new ProducesResponseTypeAttribute(typeof(ProblemDetails), StatusCodes.Status409Conflict));

            admin.MapGet("/", ListAllAsync).WithName("ListAllTranslations");
            admin.MapPost("/import", ImportAsync).WithName("ImportTranslation")
                .WithMetadata(new RequestSizeLimitAttribute(MaxImportBytes))
                .Produces<TranslationAdminDto>(StatusCodes.Status201Created);
            admin.MapPost("/{translationId:guid}/review", ReviewAsync).WithName("ReviewTranslation");
            admin.MapPost("/{translationId:guid}/publish", PublishAsync).WithName("PublishTranslation");
        }

        private static async Task<Ok<TranslationList<TranslationInfoDto>>> ListPublishedAsync(
            IQueryHandler<ListPublishedTranslationsQuery, TranslationList<TranslationInfoDto>> handler,
            CancellationToken cancellationToken) =>
            TypedResults.Ok(await handler.HandleAsync(new ListPublishedTranslationsQuery(), cancellationToken));

        private static async Task<Ok<TranslationSurahResult>> ViewSurahAsync(
            Guid translationId,
            int surah,
            IQueryHandler<ViewTranslationSurahQuery, TranslationSurahResult> handler,
            CancellationToken cancellationToken) =>
            TypedResults.Ok(await handler.HandleAsync(new ViewTranslationSurahQuery(translationId, surah), cancellationToken));

        private static async Task<Ok<TranslationVerseResult>> ViewVerseAsync(
            Guid translationId,
            int surah,
            int verse,
            IQueryHandler<ViewTranslationVerseQuery, TranslationVerseResult> handler,
            CancellationToken cancellationToken) =>
            TypedResults.Ok(await handler.HandleAsync(new ViewTranslationVerseQuery(translationId, surah, verse), cancellationToken));

        private static async Task<Ok<TranslationList<TranslationAdminDto>>> ListAllAsync(
            IQueryHandler<ListAllTranslationsQuery, TranslationList<TranslationAdminDto>> handler,
            CancellationToken cancellationToken) =>
            TypedResults.Ok(await handler.HandleAsync(new ListAllTranslationsQuery(), cancellationToken));

        private static async Task<IResult> ImportAsync(
            ImportTranslationRequest request,
            ClaimsPrincipal user,
            ICommandHandler<ImportTranslationCommand, TranslationAdminDto> handler,
            CancellationToken cancellationToken)
        {
            var command = new ImportTranslationCommand(
                user.GetUserId(), request.Language, request.Name, request.Publisher, request.SourceName, request.SourceUrl,
                request.Version, (request.Verses ?? new List<ImportTranslationVerse>()).Select(v => v is null ? null! : new TranslationTextDto(v.Surah, v.Verse, v.Text, v.Footnotes)).ToList());

            var result = await handler.HandleAsync(command, cancellationToken);

            return Results.Json(result, statusCode: StatusCodes.Status201Created);
        }

        private static async Task<Ok<TranslationAdminDto>> ReviewAsync(
            Guid translationId,
            ReviewTranslationRequest request,
            ClaimsPrincipal user,
            ICommandHandler<Uc51ReviewTranslationCommand, TranslationAdminDto> handler,
            CancellationToken cancellationToken) =>
            TypedResults.Ok(await handler.HandleAsync(
                new Uc51ReviewTranslationCommand(user.GetUserId(), translationId, request.Approve, request.Notes), cancellationToken));

        private static async Task<Ok<TranslationAdminDto>> PublishAsync(
            Guid translationId,
            ICommandHandler<Uc49PublishTranslationCommand, TranslationAdminDto> handler,
            CancellationToken cancellationToken) =>
            TypedResults.Ok(await handler.HandleAsync(new Uc49PublishTranslationCommand(translationId), cancellationToken));
    }

    /// <summary>The whole translation: every verse of the Quran once, with the texts exactly as published by the source.</summary>
    public sealed record ImportTranslationRequest(
        string Language,
        string Name,
        string Publisher,
        string SourceName,
        string SourceUrl,
        string Version,
        List<ImportTranslationVerse> Verses);

    public sealed record ImportTranslationVerse(int Surah, int Verse, string Text, string? Footnotes);

    /// <summary>Notes are required when approve is false.</summary>
    public sealed record ReviewTranslationRequest(bool Approve, string? Notes);
}
