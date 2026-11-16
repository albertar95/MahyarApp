namespace Mahyar.Application.Identity.Uc01RegisterUser
{
    /// <summary>UC-01 Register User: input as received from the caller (raw strings).</summary>
    public sealed record Uc01RegisterUserCommand(string Email, string Password, string DisplayName, string Language, string TimeZone);
}
