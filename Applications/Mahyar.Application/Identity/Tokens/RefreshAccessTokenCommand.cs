namespace Mahyar.Application.Identity.Tokens
{
    /// <summary>Refresh the access token: the refresh token as received from the caller (raw string).</summary>
    public sealed record RefreshAccessTokenCommand(string RefreshToken);
}
