using System.Security.Claims;
using Mahyar.Api.Auth;
using Mahyar.Api.RateLimiting;
using Mahyar.Application.Common;
using Mahyar.Application.Identity.PersonalData;
using Mahyar.Application.Identity.Uc55ExportMyData;
using Mahyar.Application.Identity.Uc56DeleteMyAccount;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Mahyar.Api.Endpoints
{
    /// <summary>
    /// UC-55 Export My Data and UC-56 Delete My Account. Authenticated; the user id always comes from the token.
    /// All stay usable while deletion is pending.
    /// </summary>
    public static class PersonalDataEndpoints
    {
        private const string Prefix = "/api/v1/users/me";

        public static RouteGroupBuilder MapPersonalDataEndpoints(this IEndpointRouteBuilder app)
        {
            var group = app.MapGroup(Prefix).WithTags("Personal data").WithMetadata(AllowPendingDeletion.Instance);

            group.MapPost("/exports", RequestExportAsync).WithName("RequestDataExport");
            group.MapGet("/exports", ListExportsAsync).WithName("ListDataExports");
            group.MapGet("/exports/{exportId:guid}/download", DownloadExportAsync).WithName("DownloadDataExport");

            // Rate limited like login, because it checks the password.
            group.MapPost("/deletion", RequestDeletionAsync)
                .WithName("RequestAccountDeletion")
                .RequireRateLimiting(IdentityRateLimiting.PolicyName);
            group.MapGet("/deletion", GetDeletionAsync).WithName("GetAccountDeletion");
            group.MapDelete("/deletion", CancelDeletionAsync).WithName("CancelAccountDeletion");

            return group;
        }

        private static async Task<Accepted<DataExportSummary>> RequestExportAsync(
            ClaimsPrincipal user,
            ICommandHandler<Uc55RequestDataExportCommand, DataExportSummary> handler,
            CancellationToken cancellationToken)
        {
            var result = await handler.HandleAsync(new Uc55RequestDataExportCommand(user.GetUserId()), cancellationToken);

            return TypedResults.Accepted($"{Prefix}/exports", result);
        }

        private static async Task<Ok<IReadOnlyList<DataExportSummary>>> ListExportsAsync(
            ClaimsPrincipal user,
            IQueryHandler<Uc55ListDataExportsQuery, IReadOnlyList<DataExportSummary>> handler,
            CancellationToken cancellationToken)
        {
            return TypedResults.Ok(await handler.HandleAsync(new Uc55ListDataExportsQuery(user.GetUserId()), cancellationToken));
        }

        private static async Task<FileContentHttpResult> DownloadExportAsync(
            Guid exportId,
            ClaimsPrincipal user,
            HttpContext httpContext,
            IQueryHandler<Uc55DownloadDataExportQuery, DataExportFile> handler,
            CancellationToken cancellationToken)
        {
            var file = await handler.HandleAsync(new Uc55DownloadDataExportQuery(user.GetUserId(), exportId), cancellationToken);

            // personal data: no cache may keep a copy
            httpContext.Response.Headers.CacheControl = "no-store";

            return TypedResults.File(file.Content, "application/zip", file.FileName);
        }

        private static async Task<Accepted<AccountDeletionState>> RequestDeletionAsync(
            DeleteAccountRequest request,
            ClaimsPrincipal user,
            ICommandHandler<Uc56RequestAccountDeletionCommand, AccountDeletionState> handler,
            CancellationToken cancellationToken)
        {
            var command = new Uc56RequestAccountDeletionCommand(user.GetUserId(), request.Password ?? string.Empty);
            var result = await handler.HandleAsync(command, cancellationToken);

            return TypedResults.Accepted($"{Prefix}/deletion", result);
        }

        private static async Task<Ok<AccountDeletionState>> GetDeletionAsync(
            ClaimsPrincipal user,
            IQueryHandler<Uc56GetDeletionStateQuery, AccountDeletionState> handler,
            CancellationToken cancellationToken)
        {
            return TypedResults.Ok(await handler.HandleAsync(new Uc56GetDeletionStateQuery(user.GetUserId()), cancellationToken));
        }

        private static async Task<NoContent> CancelDeletionAsync(
            ClaimsPrincipal user,
            ICommandHandler<Uc56CancelAccountDeletionCommand, AccountDeletionState> handler,
            CancellationToken cancellationToken)
        {
            await handler.HandleAsync(new Uc56CancelAccountDeletionCommand(user.GetUserId()), cancellationToken);

            return TypedResults.NoContent();
        }
    }

    /// <summary>Body of POST /api/v1/users/me/deletion: the password again (decision D46).</summary>
    public sealed record DeleteAccountRequest(string? Password);
}
