using System.Security.Claims;
using Mahyar.Api.Auth;
using Mahyar.Application.Common;
using Mahyar.Application.PersonalStudy;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Mahyar.Api.Endpoints
{
    /// <summary>
    /// Endpoints of the Personal Study context (UC-12 to UC-19). Authenticated by the default fallback policy;
    /// the user id always comes from the token.
    /// </summary>
    public static class PersonalStudyEndpoints
    {
        private const string Prefix = "/api/v1/study";

        public static RouteGroupBuilder MapPersonalStudyEndpoints(this IEndpointRouteBuilder app)
        {
            var group = app.MapGroup(Prefix).WithTags("Personal study");

            group.MapPost("/collections", CreateCollectionAsync).WithName("CreateCollection");
            group.MapGet("/collections", ListCollectionsAsync).WithName("ListCollections");
            group.MapGet("/collections/{collectionId:guid}/bookmarks", ListBookmarksAsync).WithName("ListBookmarks");

            group.MapPost("/bookmarks", BookmarkVerseAsync)
                .WithName("BookmarkVerse")
                .Produces<BookmarkDto>(StatusCodes.Status200OK)
                .Produces<BookmarkDto>(StatusCodes.Status201Created);
            group.MapDelete("/bookmarks/{bookmarkId:guid}", RemoveBookmarkAsync).WithName("RemoveBookmark");
            group.MapPost("/bookmarks/{bookmarkId:guid}/move", MoveBookmarkAsync).WithName("MoveBookmark");

            group.MapPost("/notes", AddNoteAsync).WithName("AddNote");
            group.MapGet("/notes", ListNotesAsync).WithName("ListNotes");
            group.MapPut("/notes/{noteId:guid}", UpdateNoteAsync).WithName("UpdateNote");
            group.MapDelete("/notes/{noteId:guid}", DeleteNoteAsync).WithName("DeleteNote");

            group.MapPost("/highlights", HighlightAsync).WithName("HighlightVerse");
            group.MapGet("/highlights", ListHighlightsAsync).WithName("ListHighlights");
            group.MapPut("/highlights/{highlightId:guid}", ChangeHighlightColorAsync).WithName("ChangeHighlightColor");
            group.MapDelete("/highlights/{highlightId:guid}", RemoveHighlightAsync).WithName("RemoveHighlight");

            return group;
        }

        private static async Task<Created<CollectionDto>> CreateCollectionAsync(
            CreateCollectionRequest request,
            ClaimsPrincipal user,
            ICommandHandler<Uc14CreateCollectionCommand, CollectionDto> handler,
            CancellationToken cancellationToken)
        {
            var result = await handler.HandleAsync(
                new Uc14CreateCollectionCommand(user.GetUserId(), request.Name ?? string.Empty), cancellationToken);

            return TypedResults.Created($"{Prefix}/collections/{result.Id}/bookmarks", result);
        }

        private static async Task<Ok<ItemList<CollectionDto>>> ListCollectionsAsync(
            ClaimsPrincipal user,
            IQueryHandler<ListCollectionsQuery, ItemList<CollectionDto>> handler,
            CancellationToken cancellationToken) =>
            TypedResults.Ok(await handler.HandleAsync(new ListCollectionsQuery(user.GetUserId()), cancellationToken));

        private static async Task<Ok<ItemList<BookmarkDto>>> ListBookmarksAsync(
            Guid collectionId,
            int? limit,
            string? cursor,
            ClaimsPrincipal user,
            IQueryHandler<ListBookmarksQuery, ItemList<BookmarkDto>> handler,
            CancellationToken cancellationToken) =>
            TypedResults.Ok(await handler.HandleAsync(new ListBookmarksQuery(user.GetUserId(), collectionId, limit, cursor), cancellationToken));

        // 201 for a new bookmark, 200 when the verse was already bookmarked there
        private static async Task<IResult> BookmarkVerseAsync(
            BookmarkVerseRequest request,
            ClaimsPrincipal user,
            ICommandHandler<Uc12BookmarkVerseCommand, Uc12BookmarkVerseResult> handler,
            CancellationToken cancellationToken)
        {
            var command = new Uc12BookmarkVerseCommand(user.GetUserId(), request.Surah, request.Verse, request.CollectionId);
            var result = await handler.HandleAsync(command, cancellationToken);

            return result.Created
                ? Results.Json(result.Bookmark, statusCode: StatusCodes.Status201Created)
                : Results.Ok(result.Bookmark);
        }

        private static async Task<NoContent> RemoveBookmarkAsync(
            Guid bookmarkId,
            ClaimsPrincipal user,
            ICommandHandler<Uc13RemoveBookmarkCommand, bool> handler,
            CancellationToken cancellationToken)
        {
            await handler.HandleAsync(new Uc13RemoveBookmarkCommand(user.GetUserId(), bookmarkId), cancellationToken);

            return TypedResults.NoContent();
        }

        private static async Task<Ok<BookmarkDto>> MoveBookmarkAsync(
            Guid bookmarkId,
            MoveBookmarkRequest request,
            ClaimsPrincipal user,
            ICommandHandler<Uc15MoveBookmarkCommand, BookmarkDto> handler,
            CancellationToken cancellationToken)
        {
            var command = new Uc15MoveBookmarkCommand(user.GetUserId(), bookmarkId, request.CollectionId);

            return TypedResults.Ok(await handler.HandleAsync(command, cancellationToken));
        }

        private static async Task<Created<NoteDto>> AddNoteAsync(
            AddNoteRequest request,
            ClaimsPrincipal user,
            ICommandHandler<Uc16AddNoteCommand, NoteDto> handler,
            CancellationToken cancellationToken)
        {
            var command = new Uc16AddNoteCommand(user.GetUserId(), request.Surah, request.Verse, request.Content ?? string.Empty);
            var result = await handler.HandleAsync(command, cancellationToken);

            return TypedResults.Created($"{Prefix}/notes/{result.Id}", result);
        }

        private static async Task<Ok<ItemList<NoteDto>>> ListNotesAsync(
            int? surah,
            int? verse,
            int? limit,
            string? cursor,
            ClaimsPrincipal user,
            IQueryHandler<ListNotesQuery, ItemList<NoteDto>> handler,
            CancellationToken cancellationToken) =>
            TypedResults.Ok(await handler.HandleAsync(new ListNotesQuery(user.GetUserId(), surah, verse, limit, cursor), cancellationToken));

        private static async Task<Ok<NoteDto>> UpdateNoteAsync(
            Guid noteId,
            UpdateNoteRequest request,
            ClaimsPrincipal user,
            ICommandHandler<Uc17UpdateNoteCommand, NoteDto> handler,
            CancellationToken cancellationToken)
        {
            var command = new Uc17UpdateNoteCommand(user.GetUserId(), noteId, request.Content ?? string.Empty);

            return TypedResults.Ok(await handler.HandleAsync(command, cancellationToken));
        }

        private static async Task<NoContent> DeleteNoteAsync(
            Guid noteId,
            ClaimsPrincipal user,
            ICommandHandler<Uc18DeleteNoteCommand, bool> handler,
            CancellationToken cancellationToken)
        {
            await handler.HandleAsync(new Uc18DeleteNoteCommand(user.GetUserId(), noteId), cancellationToken);

            return TypedResults.NoContent();
        }

        private static async Task<Created<HighlightDto>> HighlightAsync(
            HighlightVerseRequest request,
            ClaimsPrincipal user,
            ICommandHandler<Uc19HighlightVerseCommand, HighlightDto> handler,
            CancellationToken cancellationToken)
        {
            var command = new Uc19HighlightVerseCommand(
                user.GetUserId(), request.Surah, request.Verse, request.StartOffset, request.EndOffset,
                request.Color ?? string.Empty);
            var result = await handler.HandleAsync(command, cancellationToken);

            return TypedResults.Created($"{Prefix}/highlights/{result.Id}", result);
        }

        private static async Task<Ok<ItemList<HighlightDto>>> ListHighlightsAsync(
            int? surah,
            int? verse,
            int? limit,
            string? cursor,
            ClaimsPrincipal user,
            IQueryHandler<ListHighlightsQuery, ItemList<HighlightDto>> handler,
            CancellationToken cancellationToken) =>
            TypedResults.Ok(await handler.HandleAsync(new ListHighlightsQuery(user.GetUserId(), surah, verse, limit, cursor), cancellationToken));

        private static async Task<Ok<HighlightDto>> ChangeHighlightColorAsync(
            Guid highlightId,
            ChangeHighlightColorRequest request,
            ClaimsPrincipal user,
            ICommandHandler<Uc19ChangeHighlightColorCommand, HighlightDto> handler,
            CancellationToken cancellationToken)
        {
            var command = new Uc19ChangeHighlightColorCommand(user.GetUserId(), highlightId, request.Color ?? string.Empty);

            return TypedResults.Ok(await handler.HandleAsync(command, cancellationToken));
        }

        private static async Task<NoContent> RemoveHighlightAsync(
            Guid highlightId,
            ClaimsPrincipal user,
            ICommandHandler<Uc19RemoveHighlightCommand, bool> handler,
            CancellationToken cancellationToken)
        {
            await handler.HandleAsync(new Uc19RemoveHighlightCommand(user.GetUserId(), highlightId), cancellationToken);

            return TypedResults.NoContent();
        }
    }

    public sealed record CreateCollectionRequest(string Name);

    /// <summary>Without collectionId the bookmark goes to the default collection.</summary>
    public sealed record BookmarkVerseRequest(int Surah, int Verse, Guid? CollectionId);

    public sealed record MoveBookmarkRequest(Guid CollectionId);

    public sealed record AddNoteRequest(int Surah, int Verse, string Content);

    public sealed record UpdateNoteRequest(string Content);

    /// <summary>Offsets are UTF-16 positions in the Arabic text, end exclusive; color: Yellow, Green, Blue or Pink.</summary>
    public sealed record HighlightVerseRequest(int Surah, int Verse, int StartOffset, int EndOffset, string Color);

    public sealed record ChangeHighlightColorRequest(string Color);
}
