namespace Mahyar.Application.QuranContent
{
    /// <summary>
    /// One translation of a verse (UC-07), with what its licence asks to show: name, publisher (Translator), source,
    /// version and the footnotes of the verse.
    /// </summary>
    public sealed record TranslationDto(
        Guid TranslationId, string Language, string Translator, string Text,
        string Name, string SourceName, string SourceUrl, string Version, string? Footnotes);
}
