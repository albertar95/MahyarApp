namespace Mahyar.Application.Identity.Uc04Login
{
    /// <summary>UC-04 Login: input as received from the caller (raw strings).</summary>
    public sealed record Uc04LoginCommand(string Email, string Password);
}
