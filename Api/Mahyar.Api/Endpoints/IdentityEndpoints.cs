using System.Security.Claims;
using Mahyar.Api.Auth;
using Mahyar.Api.RateLimiting;
using Mahyar.Application.Common;
using Mahyar.Application.Identity.Tokens;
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

            // Anonymous: register, login and refresh must be reachable without a token (protected-by-default fallback policy, ADR-003 point 5).
            // Rate limited per client IP with the "identity" policy (F49).
            group.MapPost("/register", RegisterUserAsync)
                .WithName("RegisterUser")
                .AllowAnonymous()
                .WithMetadata(new Microsoft.AspNetCore.Mvc.RequestSizeLimitAttribute(8 * 1024))
                .RequireRateLimiting(IdentityRateLimiting.PolicyName)
                .Produces<RegisterUserResponse>(StatusCodes.Status201Created)
                .ProducesProblem(StatusCodes.Status400BadRequest)
                .ProducesProblem(StatusCodes.Status409Conflict)
                .ProducesProblem(StatusCodes.Status429TooManyRequests)
                .ProducesProblem(StatusCodes.Status503ServiceUnavailable);

            group.MapPost("/login", LoginAsync)
                .WithName("Login")
                .AllowAnonymous()
                .WithMetadata(new Microsoft.AspNetCore.Mvc.RequestSizeLimitAttribute(8 * 1024))
                .RequireRateLimiting(IdentityRateLimiting.PolicyName)
                .Produces<LoginResponse>(StatusCodes.Status200OK)
                .ProducesProblem(StatusCodes.Status401Unauthorized)
                .ProducesProblem(StatusCodes.Status429TooManyRequests);

            group.MapPost("/refresh", RefreshAsync)
                .WithName("RefreshToken")
                .AllowAnonymous()
                .WithMetadata(new Microsoft.AspNetCore.Mvc.RequestSizeLimitAttribute(8 * 1024))
                .RequireRateLimiting(IdentityRateLimiting.PolicyName)
                .Produces<RefreshResponse>(StatusCodes.Status200OK)
                .ProducesProblem(StatusCodes.Status401Unauthorized)
                .ProducesProblem(StatusCodes.Status429TooManyRequests);

            // Authenticated: revokes all refresh tokens of the caller (F48).
            group.MapPost("/logout", LogoutAsync)
                .WithName("Logout")
                .RequireAuthorization()
                .WithMetadata(AllowPendingDeletion.Instance)
                .Produces(StatusCodes.Status204NoContent)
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

            return TypedResults.Ok(new LoginResponse(
                result.AccessToken,
                result.ExpiresAtUtc,
                result.TokenType,
                result.RefreshToken,
                result.RefreshTokenExpiresAtUtc));
        }

        // Refresh the access token (ADR-002 point 5, F47: the refresh token travels in the JSON body)
        private static async Task<Ok<RefreshResponse>> RefreshAsync(
            RefreshRequest request,
            ICommandHandler<RefreshAccessTokenCommand, RefreshAccessTokenResult> handler,
            CancellationToken cancellationToken)
        {
            var command = new RefreshAccessTokenCommand(request.RefreshToken ?? string.Empty);

            var result = await handler.HandleAsync(command, cancellationToken);

            return TypedResults.Ok(new RefreshResponse(
                result.AccessToken,
                result.ExpiresAtUtc,
                result.TokenType,
                result.RefreshToken,
                result.RefreshTokenExpiresAtUtc));
        }

        // Logout (ADR-002 point 5, F48): the caller comes from the "sub" claim, never from the body
        private static async Task<NoContent> LogoutAsync(
            ClaimsPrincipal user,
            ICommandHandler<LogoutCommand, LogoutResult> handler,
            CancellationToken cancellationToken)
        {
            await handler.HandleAsync(new LogoutCommand(user.GetUserId()), cancellationToken);

            return TypedResults.NoContent();
        }
    }

    /// <summary>Body of POST /api/v1/identity/register (camelCase JSON).</summary>
    public sealed record RegisterUserRequest(
        string Email,
        string Password,
        string DisplayName,
        string Language,
        string TimeZone);

    /// <summary>Body of the 201 response: the id of the new user.</summary>
    public sealed record RegisterUserResponse(Guid UserId);

    /// <summary>Body of POST /api/v1/identity/login (camelCase JSON).</summary>
    public sealed record LoginRequest(string Email, string Password);

    /// <summary>Body of the 200 response of login: the access token, the refresh token and when each expires.</summary>
    public sealed record LoginResponse(string AccessToken, DateTime ExpiresAtUtc, string TokenType, string RefreshToken, DateTime RefreshTokenExpiresAtUtc);

    /// <summary>Body of POST /api/v1/identity/refresh (camelCase JSON): {"refreshToken": "..."}.</summary>
    public sealed record RefreshRequest(string RefreshToken);

    /// <summary>Body of the 200 response of refresh: a new access token and the rotated refresh token.</summary>
    public sealed record RefreshResponse(string AccessToken, DateTime ExpiresAtUtc, string TokenType, string RefreshToken, DateTime RefreshTokenExpiresAtUtc);
}
