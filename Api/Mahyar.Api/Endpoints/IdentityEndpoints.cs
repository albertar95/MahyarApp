using Mahyar.Application.Common;
using Mahyar.Application.Identity.Uc01RegisterUser;
using Mahyar.Application.Identity.Uc04Login;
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

            // Anonymous: register and login must be reachable without a token (protected-by-default fallback policy, ADR-003 point 5).
            group.MapPost("/register", RegisterUserAsync)
                .WithName("RegisterUser")
                .AllowAnonymous()
                .Produces<RegisterUserResponse>(StatusCodes.Status201Created)
                .ProducesProblem(StatusCodes.Status400BadRequest)
                .ProducesProblem(StatusCodes.Status409Conflict)
                .ProducesProblem(StatusCodes.Status503ServiceUnavailable);

            group.MapPost("/login", LoginAsync)
                .WithName("Login")
                .AllowAnonymous()
                .Produces<LoginResponse>(StatusCodes.Status200OK)
                .ProducesProblem(StatusCodes.Status401Unauthorized);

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

        // UC-04 Login
        private static async Task<Ok<LoginResponse>> LoginAsync(
            LoginRequest request,
            ICommandHandler<Uc04LoginCommand, Uc04LoginResult> handler,
            CancellationToken cancellationToken)
        {
            var command = new Uc04LoginCommand(
                request.Email ?? string.Empty,
                request.Password ?? string.Empty);

            var result = await handler.HandleAsync(command, cancellationToken);

            return TypedResults.Ok(new LoginResponse(result.AccessToken, result.ExpiresAtUtc, result.TokenType));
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

    /// <summary>Body of POST /api/v1/identity/login (camelCase JSON).</summary>
    public sealed record LoginRequest(string? Email, string? Password);

    /// <summary>Body of the 200 response of login: the access token and when it expires.</summary>
    public sealed record LoginResponse(string AccessToken, DateTime ExpiresAtUtc, string TokenType);
}
