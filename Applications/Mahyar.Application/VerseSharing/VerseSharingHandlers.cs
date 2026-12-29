using Mahyar.Application.Common;
using Mahyar.Application.QuranContent;
using Mahyar.Domain.SharedKernel;

namespace Mahyar.Application.VerseSharing
{
    /// <summary>UC-10: the text to copy. The Arabic text is exactly the stored text.</summary>
    public sealed record CopyVerseDto(string Reference, string ArabicText, string? TranslationText, string Text);

    /// <summary>UC-11: the text to share, with the verse reference and the credit of the translation. Link is not set yet.</summary>
    public sealed record ShareVerseDto(string Reference, string Title, string Text, string? Link);

    public sealed record Uc10CopyVerseQuery(int Surah, int Verse, Guid? TranslationId);

    public sealed record Uc11ShareVerseQuery(int Surah, int Verse, Guid? TranslationId);

    /// <summary>UC-10 Copy Verse and UC-11 Share Verse. Both read the verse and, if asked, one published translation.</summary>
    public sealed class VerseSharingHandlers :
        IQueryHandler<Uc10CopyVerseQuery, CopyVerseDto>,
        IQueryHandler<Uc11ShareVerseQuery, ShareVerseDto>
    {
        private readonly IQuranReadQueries _queries;

        public VerseSharingHandlers(IQuranReadQueries queries)
        {
            _queries = queries;
        }

        public async Task<CopyVerseDto> HandleAsync(Uc10CopyVerseQuery query, CancellationToken cancellationToken)
        {
            var (detail, translation) = await LoadAsync(query.Surah, query.Verse, query.TranslationId, cancellationToken);
            var arabic = detail.Verse.ArabicText;

            return new CopyVerseDto(
                Reference(detail), arabic, translation?.Text, translation is null ? arabic : arabic + "\n" + translation.Text);
        }

        public async Task<ShareVerseDto> HandleAsync(Uc11ShareVerseQuery query, CancellationToken cancellationToken)
        {
            var (detail, translation) = await LoadAsync(query.Surah, query.Verse, query.TranslationId, cancellationToken);
            var reference = Reference(detail);
            var title = $"{detail.SurahTransliteratedName} {reference}";

            var text = detail.Verse.ArabicText;
            if (translation is not null)
                text += "\n\n" + translation.Text;

            text += "\n\n— " + title;
            if (translation is not null)
                text += "\n" + translation.Name + " (" + translation.SourceName + ")";

            return new ShareVerseDto(reference, title, text, null);
        }

        private async Task<(VerseDetailDto Detail, TranslationDto? Translation)> LoadAsync(
            int surah, int verse, Guid? translationId, CancellationToken cancellationToken)
        {
            // invalid numbers throw ArgumentException before the port is called
            var reference = VerseReference.Create(surah, verse);

            var detail = await _queries.GetVerseAsync(reference, cancellationToken)
                ?? throw new NotFoundException("quran.verse_not_found", "The verse was not found.");

            if (translationId is null)
                return (detail, null);

            var translation = detail.Translations.FirstOrDefault(t => t.TranslationId == translationId.Value)
                ?? throw new NotFoundException("translation.verse_not_found", "This translation has no text for the verse.");

            return (detail, translation);
        }

        private static string Reference(VerseDetailDto detail) => $"{detail.Verse.Surah}:{detail.Verse.Verse}";
    }
}
