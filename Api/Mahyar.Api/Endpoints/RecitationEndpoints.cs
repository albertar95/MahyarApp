using Mahyar.Application.Common;
using Mahyar.Application.Recitations;
using Mahyar.Application.VerseSharing;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;

namespace Mahyar.Api.Endpoints
{
    /// <summary>
    /// UC-09 recitations (anonymous, like reading the Quran; the audio itself is streamed from the source), and the
    /// administrators' routes that register them. UC-10 copy and UC-11 share of a verse are here too.
    /// </summary>
    public static class RecitationEndpoints
    {
        public static void MapRecitationEndpoints(this IEndpointRouteBuilder app)
        {
            var reader = app.MapGroup("/api/v1/recitations").WithTags("Recitations").AllowAnonymous();
            reader.WithMetadata(
                new ProducesResponseTypeAttribute(typeof(ProblemDetails), StatusCodes.Status400BadRequest),
                new ProducesResponseTypeAttribute(typeof(ProblemDetails), StatusCodes.Status404NotFound));
            reader.MapGet("/", ListActiveAsync).WithName("ListRecitations");
            reader.MapGet("/{recitationId:guid}/surahs/{surah:int}/verses/{verse:int}", PlayAsync).WithName("PlayRecitation");

            var admin = app.MapGroup("/api/v1/content/recitations").WithTags("Content").RequireAuthorization("ContentAdministrator");
            admin.WithMetadata(
                new ProducesResponseTypeAttribute(typeof(ProblemDetails), StatusCodes.Status400BadRequest),
                new ProducesResponseTypeAttribute(typeof(ProblemDetails), StatusCodes.Status403Forbidden),
                new ProducesResponseTypeAttribute(typeof(ProblemDetails), StatusCodes.Status404NotFound),
                new ProducesResponseTypeAttribute(typeof(ProblemDetails), StatusCodes.Status409Conflict));
            admin.MapGet("/", ListAllAsync).WithName("ListAllRecitations");
            admin.MapPost("/", RegisterAsync).WithName("RegisterRecitation").Produces<RecitationDto>(StatusCodes.Status201Created);
            admin.MapPost("/{recitationId:guid}/activate", ActivateAsync).WithName("ActivateRecitation");
            admin.MapPost("/{recitationId:guid}/deactivate", DeactivateAsync).WithName("DeactivateRecitation");

            var verses = app.MapGroup("/api/v1/verses").WithTags("Quran").AllowAnonymous();
            verses.WithMetadata(
                new ProducesResponseTypeAttribute(typeof(ProblemDetails), StatusCodes.Status400BadRequest),
                new ProducesResponseTypeAttribute(typeof(ProblemDetails), StatusCodes.Status404NotFound));
            verses.MapGet("/{surah:int}/{verse:int}/copy", CopyAsync).WithName("CopyVerse");
            verses.MapGet("/{surah:int}/{verse:int}/share", ShareAsync).WithName("ShareVerse");
        }

        private static async Task<Ok<RecitationList>> ListActiveAsync(
            IQueryHandler<ListRecitationsQuery, RecitationList> handler, CancellationToken cancellationToken) =>
            TypedResults.Ok(await handler.HandleAsync(new ListRecitationsQuery(false), cancellationToken));

        private static async Task<Ok<VerseAudioDto>> PlayAsync(
            Guid recitationId, int surah, int verse,
            IQueryHandler<Uc09PlayRecitationQuery, VerseAudioDto> handler, CancellationToken cancellationToken) =>
            TypedResults.Ok(await handler.HandleAsync(new Uc09PlayRecitationQuery(recitationId, surah, verse), cancellationToken));

        private static async Task<Ok<RecitationList>> ListAllAsync(
            IQueryHandler<ListRecitationsQuery, RecitationList> handler, CancellationToken cancellationToken) =>
            TypedResults.Ok(await handler.HandleAsync(new ListRecitationsQuery(true), cancellationToken));

        private static async Task<IResult> RegisterAsync(
            RegisterRecitationRequest request,
            ICommandHandler<RegisterRecitationCommand, RecitationDto> handler, CancellationToken cancellationToken)
        {
            var result = await handler.HandleAsync(
                new RegisterRecitationCommand(request.ReciterName, request.UrlTemplate, request.SourceName, request.SourceUrl, request.LicenceNote),
                cancellationToken);

            return Results.Json(result, statusCode: StatusCodes.Status201Created);
        }

        private static async Task<Ok<RecitationDto>> ActivateAsync(
            Guid recitationId, ICommandHandler<SetRecitationActiveCommand, RecitationDto> handler, CancellationToken cancellationToken) =>
            TypedResults.Ok(await handler.HandleAsync(new SetRecitationActiveCommand(recitationId, true), cancellationToken));

        private static async Task<Ok<RecitationDto>> DeactivateAsync(
            Guid recitationId, ICommandHandler<SetRecitationActiveCommand, RecitationDto> handler, CancellationToken cancellationToken) =>
            TypedResults.Ok(await handler.HandleAsync(new SetRecitationActiveCommand(recitationId, false), cancellationToken));

        /// <summary>translationId is optional: the text of one published translation is added.</summary>
        private static async Task<Ok<CopyVerseDto>> CopyAsync(
            int surah, int verse, Guid? translationId,
            IQueryHandler<Uc10CopyVerseQuery, CopyVerseDto> handler, CancellationToken cancellationToken) =>
            TypedResults.Ok(await handler.HandleAsync(new Uc10CopyVerseQuery(surah, verse, translationId), cancellationToken));

        private static async Task<Ok<ShareVerseDto>> ShareAsync(
            int surah, int verse, Guid? translationId,
            IQueryHandler<Uc11ShareVerseQuery, ShareVerseDto> handler, CancellationToken cancellationToken) =>
            TypedResults.Ok(await handler.HandleAsync(new Uc11ShareVerseQuery(surah, verse, translationId), cancellationToken));
    }

    /// <summary>
    /// urlTemplate is an https address with {surah} and {verse} (or zero-padded {surah3} and {verse3}), for example
    /// https://host/audio/{surah3}{verse3}.mp3. The licence note says what the rights holder allows.
    /// </summary>
    public sealed record RegisterRecitationRequest(
        string ReciterName, string UrlTemplate, string SourceName, string SourceUrl, string LicenceNote);
}
