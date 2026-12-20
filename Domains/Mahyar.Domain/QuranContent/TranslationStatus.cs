namespace Mahyar.Domain.QuranContent
{
    /// <summary>
    /// Where a translation is in the two-person process (OD5): submitted by an administrator, reviewed by a second
    /// person, then published. Rejected and Published are final.
    /// </summary>
    public enum TranslationStatus
    {
        InReview = 1,
        Approved = 2,
        Rejected = 3,
        Published = 4,
    }
}
