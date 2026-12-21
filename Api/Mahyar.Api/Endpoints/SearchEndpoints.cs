using Mahyar.Application.Common;
using Mahyar.Application.Search;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace Mahyar.Api.Endpoints
{
    /// <summary>
    /// UC-32 keyword search is anonymous like reading the Quran. Rebuilding the index (UC-53) needs the
    /// ContentAdministrator role.
    /// </summary>
    public static class SearchEndpoints
    {
        public static void MapSearchEndpoints(this IEndpointRouteBuilder app)
        {
            var reader = app.MapGroup("/api/v1/search").WithTags("Search").AllowAnonymous();
            reader.WithMetadata(new ProducesResponseTypeAttribute(typeof(ProblemDetails), StatusCodes.Status400BadRequest));
            reader.MapGet("/", SearchAsync).WithName("Search").RequireRateLimiting(Mahyar.Api.RateLimiting.SearchRateLimiting.PolicyName);

            var admin = app.MapGroup("/api/v1/content/search").WithTags("Content").RequireAuthorization("ContentAdministrator");
            admin.WithMetadata(new ProducesResponseTypeAttribute(typeof(ProblemDetails), StatusCodes.Status403Forbidden));
            admin.MapPost("/rebuild", RebuildAsync).WithName("RebuildSearchIndex");
        }

        /// <summary>q is the search text; kind is Quran, Translation or Tafsir; sourceId limits the search to one translation or tafsir.</summary>
        private static async Task<Ok<SearchResultDto>> SearchAsync(
            string? q,
            SearchSourceKind? kind,
            Guid? sourceId,
            IQueryHandler<Uc32SearchQuery, SearchResultDto> handler,
            CancellationToken cancellationToken,
            int offset = 0,
            int limit = 20) =>
            TypedResults.Ok(await handler.HandleAsync(new Uc32SearchQuery(q, kind, sourceId, offset, limit), cancellationToken));

        private static async Task<Ok<SearchRebuildResultDto>> RebuildAsync(
            ICommandHandler<Uc53RebuildIndexCommand, SearchRebuildResultDto> handler,
            CancellationToken cancellationToken) =>
            TypedResults.Ok(await handler.HandleAsync(new Uc53RebuildIndexCommand(), cancellationToken));
    }
}
