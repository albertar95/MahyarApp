using RequiredAttribute = System.ComponentModel.DataAnnotations.RequiredAttribute;
using Mahyar.Application.Common;
using Mahyar.Application.QuranContent.Uc48ImportQuranContent;
using Mahyar.Domain.QuranContent;
using Mahyar.Domain.QuranContent.Services;

namespace Mahyar.Api.Endpoints
{
    /// <summary>
    /// Content administration endpoints under /api/v1/content (ADR-003 points 1 and 5). The whole group requires the
    /// ContentAdministrator role. Thin: bind, map to the command, call one handler, map the result.
    /// </summary>
    public static class ContentEndpoints
    {
        private const string Prefix = "/api/v1/content";

        public static RouteGroupBuilder MapContentEndpoints(this IEndpointRouteBuilder app)
        {
            var group = app.MapGroup(Prefix)
                .WithTags("Content")
                .RequireAuthorization("ContentAdministrator");

            // UC-48 Import Quranic Content
            group.MapPost("/quran/import", ImportQuranContentAsync)
                .WithName("ImportQuranContent")
                .Produces<Uc48ImportQuranContentResult>(StatusCodes.Status201Created)
                .ProducesProblem(StatusCodes.Status400BadRequest)
                .ProducesProblem(StatusCodes.Status401Unauthorized)
                .ProducesProblem(StatusCodes.Status403Forbidden)
                .ProducesProblem(StatusCodes.Status409Conflict);

            return group;
        }

        // UC-48 Import Quranic Content
        private static async Task<IResult> ImportQuranContentAsync(
            ImportQuranContentRequest request,
            ICommandHandler<Uc48ImportQuranContentCommand, Uc48ImportQuranContentResult> handler,
            CancellationToken cancellationToken)
        {
            var surahs = (request.Surahs ?? new List<ImportSurahRequest>())
                .Select(MapSurah)
                .ToList();

            var command = new Uc48ImportQuranContentCommand(
                request.Source ?? string.Empty,
                request.Version ?? string.Empty,
                surahs);

            var result = await handler.HandleAsync(command, cancellationToken);

            // No Location header: no resource route exists for an import (decision F35).
            return Results.Json(result, statusCode: StatusCodes.Status201Created);
        }

        private static SurahImportData MapSurah(ImportSurahRequest surah)
        {
            if (surah.RevelationType is not { } revelationType || !Enum.IsDefined(revelationType))
            {
                throw new ValidationException("content.revelation_required", "Each surah needs a valid revelation type.");
            }

            var verses = (surah.Verses ?? new List<ImportVerseRequest>())
                .Select(verse => new VerseImportData(
                    verse.VerseNumber,
                    verse.ArabicText ?? string.Empty,
                    verse.Juz,
                    verse.Hizb,
                    verse.Page,
                    verse.Ruku))
                .ToList();

            return new SurahImportData(
                surah.Number,
                surah.ArabicName ?? string.Empty,
                surah.TransliteratedName ?? string.Empty,
                surah.EnglishMeaning ?? string.Empty,
                revelationType,
                surah.OrderOfRevelation,
                verses);
        }
    }

    /// <summary>Body of POST /api/v1/content/quran/import (camelCase JSON).</summary>
    public sealed record ImportQuranContentRequest(
        string Source,
        string Version,
        List<ImportSurahRequest> Surahs);

    /// <summary>One surah of the import body; revelationType is "Meccan" or "Medinan".</summary>
    public sealed record ImportSurahRequest(
        int Number,
        string ArabicName,
        string TransliteratedName,
        string EnglishMeaning,
        [property: Required] RevelationType? RevelationType,
        [property: Required] int? OrderOfRevelation,
        List<ImportVerseRequest> Verses);

    /// <summary>One verse of the import body.</summary>
    public sealed record ImportVerseRequest(
        int VerseNumber,
        string ArabicText,
        int Juz,
        int Hizb,
        int Page,
        int Ruku);
}
