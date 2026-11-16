namespace Mahyar.Application.Identity
{
    /// <summary>Why the identity account refused a login (UC-04).</summary>
    public enum AuthenticationFailure
    {
        InvalidCredentials,
        LockedOut,
        NotEnabled
    }
}
