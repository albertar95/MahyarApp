using Mahyar.Application.Common;
using Mahyar.Application.QuranContent;
using Mahyar.Application.QuranContent.Uc05BrowseSurahs;
using Mahyar.Application.QuranContent.Uc06OpenSurah;
using Mahyar.Application.QuranContent.Uc07OpenVerse;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Mahyar.Api.Endpoints
{
    /// <summary>
    /// Anonymous Quran reading endpoints (UC-05, UC-06, UC-07) under /api/v1/quran (ADR-003 point 1).
    /// Thin: bind, call one handler, map the result. Errors go to ProblemDetailsExceptionHandler.
    /// </summary>
    public static class QuranEndpoints
    {
        private const string Prefix = "/api/v1/quran";

        public static RouteGroupBuilder MapQuranEndpoints(this IEndpointRouteBuilder app)
        {
            // Anonymous by decision D21: Quran reading stays public when authentication arrives in sprint 5.
            var group = app.MapGroup(Prefix)
                .WithTags("Quran")
                .AllowAnonymous();

            // UC-05 Browse Surahs
            group.MapGet("/surahs", BrowseSurahsAsync)
                .WithName("BrowseSurahs")
                .Produces<Uc05BrowseSurahsResult>(StatusCodes.Status200OK)
                .ProducesProblem(StatusCodes.Status404NotFound);

            // UC-06 Open Surah
            group.MapGet("/surahs/{surahNumber:int}", OpenSurahAsync)
                .WithName("OpenSurah")
                .Produces<SurahDetailDto>(StatusCodes.Status200OK)
                .ProducesProblem(StatusCodes.Status400BadRequest)
                .ProducesProblem(StatusCodes.Status404NotFound);

            // UC-07 Open Verse
            group.MapGet("/surahs/{surahNumber:int}/verses/{verseNumber:int}", OpenVerseAsync)
                .WithName("OpenVerse")
                .Produces<VerseDetailDto>(StatusCodes.Status200OK)
                .ProducesProblem(StatusCodes.Status400BadRequest)
                .ProducesProblem(StatusCodes.Status404NotFound);

            return group;
        }

        // UC-05 Browse Surahs
        private static async Task<Ok<Uc05BrowseSurahsResult>> BrowseSurahsAsync(
            IQueryHandler<Uc05BrowseSurahsQuery, Uc05BrowseSurahsResult> handler,
            CancellationToken cancellationToken)
        {
            var result = await handler.HandleAsync(new Uc05BrowseSurahsQuery(), cancellationToken);

            return TypedResults.Ok(result);
        }

        // UC-06 Open Surah
        private static async Task<Ok<SurahDetailDto>> OpenSurahAsync(
            int surahNumber,
            IQueryHandler<Uc06OpenSurahQuery, SurahDetailDto> handler,
            CancellationToken cancellationToken)
        {
            var result = await handler.HandleAsync(new Uc06OpenSurahQuery(surahNumber), cancellationToken);

            return TypedResults.Ok(result);
        }

        // UC-07 Open Verse
        private static async Task<Ok<VerseDetailDto>> OpenVerseAsync(
            int surahNumber,
            int verseNumber,
            IQueryHandler<Uc07OpenVerseQuery, VerseDetailDto> handler,
            CancellationToken cancellationToken)
        {
            var result = await handler.HandleAsync(new Uc07OpenVerseQuery(surahNumber, verseNumber), cancellationToken);

            return TypedResults.Ok(result);
        }
    }
}
