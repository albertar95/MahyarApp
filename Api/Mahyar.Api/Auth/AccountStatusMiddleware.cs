using Mahyar.Api.ErrorHandling;
using Mahyar.Application.Identity.PersonalData;
using Mahyar.Domain.SharedKernel;
using Microsoft.AspNetCore.Authorization;

namespace Mahyar.Api.Auth
{
    /// <summary>Endpoint metadata: still usable while the caller's account is pending deletion (UC-56).</summary>
    public sealed class AllowPendingDeletion
    {
        public static readonly AllowPendingDeletion Instance = new();
    }

    /// <summary>
    /// Checks the caller's account on every authenticated request (UC-56): an access token outlives the deletion
    /// request and even the deletion. A deleted user gets 401; a user pending deletion gets 403 except on endpoints
    /// marked <see cref="AllowPendingDeletion"/>. Anonymous endpoints are not affected.
    /// </summary>
    public sealed class AccountStatusMiddleware
    {
        public const string PendingDeletionCode = "identity.account_pending_deletion";

        private readonly RequestDelegate _next;

        public AccountStatusMiddleware(RequestDelegate next)
        {
            _next = next;
        }

        public async Task InvokeAsync(HttpContext context, IAccountStatusQueries statuses)
        {
            var endpoint = context.GetEndpoint();
            if (endpoint is null
                || endpoint.Metadata.GetMetadata<IAllowAnonymous>() is not null
                || context.User.Identity?.IsAuthenticated != true)
            {
                await _next(context);
                return;
            }

            var status = await statuses.GetStatusAsync(UserId.From(context.User.GetUserId()), context.RequestAborted);

            if (status == AccountStatus.Missing)
            {
                await ProblemDetailsExceptionHandler.WriteProblemAsync(
                    context, StatusCodes.Status401Unauthorized, "auth.unauthenticated");
                return;
            }

            if (status == AccountStatus.PendingDeletion && endpoint.Metadata.GetMetadata<AllowPendingDeletion>() is null)
            {
                await ProblemDetailsExceptionHandler.WriteProblemAsync(
                    context, StatusCodes.Status403Forbidden, PendingDeletionCode);
                return;
            }

            await _next(context);
        }
    }
}
