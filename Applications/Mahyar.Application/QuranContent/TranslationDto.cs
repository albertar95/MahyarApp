namespace Mahyar.Application.QuranContent
{
    /// <summary>One translation of a verse (UC-07).</summary>
    public sealed record TranslationDto(Guid TranslationId, string Language, string Translator, string Text);
}
