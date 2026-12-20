using Mahyar.Application.Common;
using Mahyar.Application.QuranContent;
using Mahyar.Domain.QuranContent;
using Mahyar.Domain.SharedKernel;

namespace Mahyar.Application.Translations
{
    public sealed record ImportTranslationCommand(
        Guid SubmittedBy, string Language, string Name, string Publisher, string SourceName, string SourceUrl,
        string Version, IReadOnlyList<TranslationTextDto> Verses);

    /// <summary>
    /// Imports a translation of the whole Quran and submits it for review (the step before UC-51). The Quran text
    /// must be imported first, and every verse must have exactly one text.
    /// </summary>
    public sealed class ImportTranslationHandler : ICommandHandler<ImportTranslationCommand, TranslationAdminDto>
    {
        public const int MaxTextLength = 10_000;
        public const int MaxFootnotesLength = 20_000;

        private readonly ITranslationRepository _translations;
        private readonly ITranslationVerseStore _verseStore;
        private readonly IQuranReadQueries _quran;
        private readonly IUnitOfWork _unitOfWork;
        private readonly TimeProvider _timeProvider;

        public ImportTranslationHandler(
            ITranslationRepository translations, ITranslationVerseStore verseStore, IQuranReadQueries quran,
            IUnitOfWork unitOfWork, TimeProvider timeProvider)
        {
            _translations = translations;
            _verseStore = verseStore;
            _quran = quran;
            _unitOfWork = unitOfWork;
            _timeProvider = timeProvider;
        }

        public async Task<TranslationAdminDto> HandleAsync(ImportTranslationCommand command, CancellationToken cancellationToken)
        {
            if (command.Verses is null || command.Verses.Any(v => v is null))
                throw new ValidationException("translation.incomplete", "The verses are missing.");

            if (!Uri.TryCreate(command.SourceUrl, UriKind.Absolute, out var sourceUrl) || sourceUrl.Scheme != Uri.UriSchemeHttps)
                throw new ValidationException("translation.invalid_source_url", "The source URL must be an https address.");

            var language = Language.Create(command.Language ?? string.Empty);

            var surahs = await _quran.ListSurahsAsync(cancellationToken);
            if (surahs.Count == 0)
                throw new ConflictException("content.quran_not_imported", "The Quran text has not been imported yet.");

            CheckVerses(command.Verses, surahs.Sum(s => s.NumberOfVerses), surahs.ToDictionary(s => s.Number, s => s.NumberOfVerses));

            var version = command.Version?.Trim() ?? string.Empty;
            var sourceName = command.SourceName?.Trim() ?? string.Empty;
            if (await _translations.ExistsAsync(language, sourceName, version, cancellationToken))
                throw new ConflictException("translation.already_imported", "This version of the translation was already imported.");

            var translation = Translation.Submit(
                TranslationId.New(), language, command.Name, command.Publisher, command.SourceName, command.SourceUrl,
                command.Version, command.Verses.Count, UserId.From(command.SubmittedBy),
                _timeProvider.GetUtcNow().UtcDateTime);

            _translations.Add(translation);
            _verseStore.AddRange(translation.Id, command.Verses);
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            return TranslationAdminDto.From(translation);
        }

        private static void CheckVerses(
            IReadOnlyList<TranslationTextDto> verses, int expectedCount, IReadOnlyDictionary<int, int> versesPerSurah)
        {
            if (verses.Count != expectedCount)
                throw new ValidationException("translation.incomplete", $"The translation must have all {expectedCount} verses.");

            var seen = new HashSet<(int, int)>();
            foreach (var verse in verses)
            {
                if (!versesPerSurah.TryGetValue(verse.Surah, out var count) || verse.Verse < 1 || verse.Verse > count)
                    throw new ValidationException("translation.unknown_verse", $"Verse {verse.Surah}:{verse.Verse} does not exist.");

                if (!seen.Add((verse.Surah, verse.Verse)))
                    throw new ValidationException("translation.duplicate_verse", $"Verse {verse.Surah}:{verse.Verse} appears twice.");

                if (string.IsNullOrWhiteSpace(verse.Text) || verse.Text.Length > MaxTextLength
                    || (verse.Footnotes?.Length ?? 0) > MaxFootnotesLength)
                    throw new ValidationException("translation.invalid_text", $"The text of verse {verse.Surah}:{verse.Verse} is not valid.");
            }
        }
    }

    internal static class TranslationRules
    {
        public static async Task<Translation> RequireAsync(
            ITranslationRepository translations, Guid id, CancellationToken cancellationToken) =>
            await translations.GetByIdAsync(TranslationId.From(id), cancellationToken)
                ?? throw new NotFoundException("translation.not_found", "The translation was not found.");
    }

    public sealed record Uc51ReviewTranslationCommand(Guid ReviewerId, Guid TranslationId, bool Approve, string? Notes);

    /// <summary>UC-51 Review Content, for translations. The reviewer must not be the person who submitted it.</summary>
    public sealed class Uc51ReviewTranslationHandler : ICommandHandler<Uc51ReviewTranslationCommand, TranslationAdminDto>
    {
        private readonly ITranslationRepository _translations;
        private readonly IUnitOfWork _unitOfWork;
        private readonly TimeProvider _timeProvider;

        public Uc51ReviewTranslationHandler(ITranslationRepository translations, IUnitOfWork unitOfWork, TimeProvider timeProvider)
        {
            _translations = translations;
            _unitOfWork = unitOfWork;
            _timeProvider = timeProvider;
        }

        public async Task<TranslationAdminDto> HandleAsync(Uc51ReviewTranslationCommand command, CancellationToken cancellationToken)
        {
            var translation = await TranslationRules.RequireAsync(_translations, command.TranslationId, cancellationToken);
            var reviewer = UserId.From(command.ReviewerId);
            var now = _timeProvider.GetUtcNow().UtcDateTime;

            if (command.Approve)
                translation.Approve(reviewer, command.Notes, now);
            else
                translation.Reject(reviewer, command.Notes ?? string.Empty, now);

            await _unitOfWork.SaveChangesAsync(cancellationToken);

            return TranslationAdminDto.From(translation);
        }
    }

    public sealed record Uc49PublishTranslationCommand(Guid TranslationId);

    /// <summary>UC-49 Publish Translation. Only an approved translation can be published.</summary>
    public sealed class Uc49PublishTranslationHandler : ICommandHandler<Uc49PublishTranslationCommand, TranslationAdminDto>
    {
        private readonly ITranslationRepository _translations;
        private readonly IUnitOfWork _unitOfWork;
        private readonly TimeProvider _timeProvider;

        public Uc49PublishTranslationHandler(ITranslationRepository translations, IUnitOfWork unitOfWork, TimeProvider timeProvider)
        {
            _translations = translations;
            _unitOfWork = unitOfWork;
            _timeProvider = timeProvider;
        }

        public async Task<TranslationAdminDto> HandleAsync(Uc49PublishTranslationCommand command, CancellationToken cancellationToken)
        {
            var translation = await TranslationRules.RequireAsync(_translations, command.TranslationId, cancellationToken);

            translation.Publish(_timeProvider.GetUtcNow().UtcDateTime);
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            return TranslationAdminDto.From(translation);
        }
    }
}
