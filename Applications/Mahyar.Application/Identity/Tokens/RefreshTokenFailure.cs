namespace Mahyar.Application.Identity.Tokens
{
    /// <summary>Why a refresh token was refused (ADR-002 point 5). Never shown to the caller (F50).</summary>
    public enum RefreshTokenFailure
    {
        Invalid = 1,
        Expired = 2,
        ReuseDetected = 3,
        AccountUnavailable = 4
    }
}
