namespace Mahyar.Application.Identity
{
    /// <summary>Why the identity provider refused to create an account.</summary>
    public enum AccountCreationFailure
    {
        DuplicateEmail,
        PasswordRejected,
        ProviderUnavailable
    }
}
