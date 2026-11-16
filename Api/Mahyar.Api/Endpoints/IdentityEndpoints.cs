using Mahyar.Application.Common;
using Mahyar.Application.Identity.Uc01RegisterUser;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Mahyar.Api.Endpoints
{
    /// <summary>Endpoints of the Identity bounded context (ADR-003 point 1). Thin: bind, call one handler, map the result.</summary>
    public static class IdentityEndpoints
    {
        private const string Prefix = "/api/v1/identity";

        public static RouteGroupBuilder MapIdentityEndpoints(this IEndpointRouteBuilder app)
        {
            var group = app.MapGroup(Prefix).WithTags("Identity");

            // Anonymous: no authentication handler exists in this sprint (decision F18).
            group.MapPost("/register", RegisterUserAsync)
                .WithName("RegisterUser")
                .Produces<RegisterUserResponse>(StatusCodes.Status201Created)
                .ProducesProblem(StatusCodes.Status400BadRequest)
                .ProducesProblem(StatusCodes.Status409Conflict)
                .ProducesProblem(StatusCodes.Status503ServiceUnavailable);

            return group;
        }

        // UC-01 Register User
        private static async Task<Created<RegisterUserResponse>> RegisterUserAsync(
            RegisterUserRequest request,
            ICommandHandler<Uc01RegisterUserCommand, Uc01RegisterUserResult> handler,
            CancellationToken cancellationToken)
        {
            var command = new Uc01RegisterUserCommand(
                request.Email ?? string.Empty,
                request.Password ?? string.Empty,
                request.DisplayName ?? string.Empty,
                request.Language ?? string.Empty,
                request.TimeZone ?? string.Empty);

            var result = await handler.HandleAsync(command, cancellationToken);

            return TypedResults.Created(
                $"{Prefix}/users/{result.UserId}",
                new RegisterUserResponse(result.UserId));
        }
    }

    /// <summary>Body of POST /api/v1/identity/register (camelCase JSON).</summary>
    public sealed record RegisterUserRequest(
        string? Email,
        string? Password,
        string? DisplayName,
        string? Language,
        string? TimeZone);

    /// <summary>Body of the 201 response: the id of the new user.</summary>
    public sealed record RegisterUserResponse(Guid UserId);
}
