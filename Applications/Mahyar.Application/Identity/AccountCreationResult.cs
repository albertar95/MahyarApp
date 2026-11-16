namespace Mahyar.Application.Identity
{
    /// <summary>Outcome of <see cref="IAccountGateway.CreateDisabledAccountAsync"/>.</summary>
    public sealed record AccountCreationResult(bool Succeeded, AccountCreationFailure? Failure)
    {
        public static AccountCreationResult Success() => new(true, null);

        public static AccountCreationResult Failed(AccountCreationFailure failure) => new(false, failure);
    }
}
