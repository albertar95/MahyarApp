using System.Security.Claims;
using Mahyar.Api.Auth;
using Mahyar.Application.Common;
using Mahyar.Application.Identity.Uc02UpdateProfile;
using Mahyar.Application.Identity.Uc03UpdatePreferences;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Mahyar.Api.Endpoints
{
    /// <summary>
    /// Endpoints of the user profile and preferences (UC-02, UC-03). Authenticated by the default fallback policy.
    /// Thin: bind, take the caller's id from the token (never from the request), call one handler, map the result.
    /// </summary>
    public static class UserEndpoints
    {
        private const string Prefix = "/api/v1/users";

        public static RouteGroupBuilder MapUserEndpoints(this IEndpointRouteBuilder app)
        {
            var group = app.MapGroup(Prefix).WithTags("Users");

            // UC-02 Update User Profile
            group.MapPut("/me/profile", UpdateProfileAsync)
                .WithName("UpdateUserProfile");

            // UC-03 Update User Preferences
            group.MapPut("/me/preferences", UpdatePreferencesAsync)
                .WithName("UpdateUserPreferences");

            return group;
        }

        // UC-02 Update User Profile
        private static async Task<Ok<Uc02UpdateProfileResult>> UpdateProfileAsync(
            UpdateProfileRequest request,
            ClaimsPrincipal user,
            ICommandHandler<Uc02UpdateProfileCommand, Uc02UpdateProfileResult> handler,
            CancellationToken cancellationToken)
        {
            var command = new Uc02UpdateProfileCommand(
                user.GetUserId(),
                request.DisplayName ?? string.Empty,
                request.Bio,
                request.AvatarUrl);

            var result = await handler.HandleAsync(command, cancellationToken);

            return TypedResults.Ok(result);
        }

        // UC-03 Update User Preferences
        private static async Task<Ok<Uc03UpdatePreferencesResult>> UpdatePreferencesAsync(
            UpdatePreferencesRequest request,
            ClaimsPrincipal user,
            ICommandHandler<Uc03UpdatePreferencesCommand, Uc03UpdatePreferencesResult> handler,
            CancellationToken cancellationToken)
        {
            var command = new Uc03UpdatePreferencesCommand(
                user.GetUserId(),
                request.Language ?? string.Empty,
                request.Theme ?? string.Empty,
                request.NotificationsEnabled);

            var result = await handler.HandleAsync(command, cancellationToken);

            return TypedResults.Ok(result);
        }
    }

    /// <summary>Body of PUT /api/v1/users/me/profile (camelCase JSON). Full replacement: a null Bio or AvatarUrl clears it.</summary>
    public sealed record UpdateProfileRequest(string? DisplayName, string? Bio, string? AvatarUrl);

    /// <summary>Body of PUT /api/v1/users/me/preferences (camelCase JSON). Full replacement; the handler validates the values.</summary>
    public sealed record UpdatePreferencesRequest(string? Language, string? Theme, bool NotificationsEnabled);
}
