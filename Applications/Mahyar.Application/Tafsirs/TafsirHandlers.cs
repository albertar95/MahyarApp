using Mahyar.Application.Common;
using Mahyar.Application.QuranContent;
using Mahyar.Domain.QuranContent;
using Mahyar.Domain.SharedKernel;

namespace Mahyar.Application.Tafsirs
{
    public sealed record ImportTafsirCommand(
        Guid SubmittedBy, string Language, string Name, string Author, string SourceName, string SourceUrl,
        string Version, IReadOnlyList<TafsirTextDto> Verses);

    /// <summary>
    /// Imports a tafsir and submits it for review (the step before UC-51). The Quran text
    /// must be imported first, and every verse must have exactly one text.
    /// </summary>
    public sealed class ImportTafsirHandler : ICommandHandler<ImportTafsirCommand, TafsirAdminDto>
    {
        public const int MaxTextLength = 100_000;

        private readonly ITafsirRepository _tafsirs;
        private readonly ITafsirVerseStore _verseStore;
        private readonly IQuranReadQueries _quran;
        private readonly IUnitOfWork _unitOfWork;
        private readonly TimeProvider _timeProvider;

        public ImportTafsirHandler(
            ITafsirRepository tafsirs, ITafsirVerseStore verseStore, IQuranReadQueries quran,
            IUnitOfWork unitOfWork, TimeProvider timeProvider)
        {
            _tafsirs = tafsirs;
            _verseStore = verseStore;
            _quran = quran;
            _unitOfWork = unitOfWork;
            _timeProvider = timeProvider;
        }

        public async Task<TafsirAdminDto> HandleAsync(ImportTafsirCommand command, CancellationToken cancellationToken)
        {
            if (command.Verses is null || command.Verses.Any(v => v is null))
                throw new ValidationException("tafsir.incomplete", "The verses are missing.");

            if (!Uri.TryCreate(command.SourceUrl, UriKind.Absolute, out var sourceUrl) || sourceUrl.Scheme != Uri.UriSchemeHttps)
                throw new ValidationException("tafsir.invalid_source_url", "The source URL must be an https address.");

            var language = Language.Create(command.Language ?? string.Empty);

            var surahs = await _quran.ListSurahsAsync(cancellationToken);
            if (surahs.Count == 0)
                throw new ConflictException("content.quran_not_imported", "The Quran text has not been imported yet.");

            CheckVerses(command.Verses, surahs.ToDictionary(s => s.Number, s => s.NumberOfVerses));

            var version = command.Version?.Trim() ?? string.Empty;
            var sourceName = command.SourceName?.Trim() ?? string.Empty;
            if (await _tafsirs.ExistsAsync(language, sourceName, version, cancellationToken))
                throw new ConflictException("tafsir.already_imported", "This version of the tafsir was already imported.");

            var tafsir = Tafsir.Submit(
                TafsirId.New(), language, command.Name, command.Author, command.SourceName, command.SourceUrl,
                command.Version, command.Verses.Count, UserId.From(command.SubmittedBy),
                _timeProvider.GetUtcNow().UtcDateTime);

            _tafsirs.Add(tafsir);
            _verseStore.AddRange(tafsir.Id, command.Verses);
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            return TafsirAdminDto.From(tafsir);
        }

        // a tafsir does not have to cover every verse, but it must have at least one
        private static void CheckVerses(IReadOnlyList<TafsirTextDto> verses, IReadOnlyDictionary<int, int> versesPerSurah)
        {
            if (verses.Count == 0)
                throw new ValidationException("tafsir.incomplete", "The tafsir has no verses.");

            var seen = new HashSet<(int, int)>();
            foreach (var verse in verses)
            {
                if (!versesPerSurah.TryGetValue(verse.Surah, out var count) || verse.Verse < 1 || verse.Verse > count)
                    throw new ValidationException("tafsir.unknown_verse", $"Verse {verse.Surah}:{verse.Verse} does not exist.");

                if (!seen.Add((verse.Surah, verse.Verse)))
                    throw new ValidationException("tafsir.duplicate_verse", $"Verse {verse.Surah}:{verse.Verse} appears twice.");

                if (string.IsNullOrWhiteSpace(verse.Text) || verse.Text.Length > MaxTextLength)
                    throw new ValidationException("tafsir.invalid_text", $"The text of verse {verse.Surah}:{verse.Verse} is not valid.");
            }
        }
    }

    internal static class TafsirRules
    {
        public static async Task<Tafsir> RequireAsync(
            ITafsirRepository tafsirs, Guid id, CancellationToken cancellationToken) =>
            await tafsirs.GetByIdAsync(TafsirId.From(id), cancellationToken)
                ?? throw new NotFoundException("tafsir.not_found", "The tafsir was not found.");
    }

    public sealed record Uc51ReviewTafsirCommand(Guid ReviewerId, Guid TafsirId, bool Approve, string? Notes);

    /// <summary>UC-51 Review Content, for tafsirs. The reviewer must not be the person who submitted it.</summary>
    public sealed class Uc51ReviewTafsirHandler : ICommandHandler<Uc51ReviewTafsirCommand, TafsirAdminDto>
    {
        private readonly ITafsirRepository _tafsirs;
        private readonly IUnitOfWork _unitOfWork;
        private readonly TimeProvider _timeProvider;

        public Uc51ReviewTafsirHandler(ITafsirRepository tafsirs, IUnitOfWork unitOfWork, TimeProvider timeProvider)
        {
            _tafsirs = tafsirs;
            _unitOfWork = unitOfWork;
            _timeProvider = timeProvider;
        }

        public async Task<TafsirAdminDto> HandleAsync(Uc51ReviewTafsirCommand command, CancellationToken cancellationToken)
        {
            var tafsir = await TafsirRules.RequireAsync(_tafsirs, command.TafsirId, cancellationToken);
            var reviewer = UserId.From(command.ReviewerId);
            var now = _timeProvider.GetUtcNow().UtcDateTime;

            if (command.Approve)
                tafsir.Approve(reviewer, command.Notes, now);
            else
                tafsir.Reject(reviewer, command.Notes ?? string.Empty, now);

            await _unitOfWork.SaveChangesAsync(cancellationToken);

            return TafsirAdminDto.From(tafsir);
        }
    }

    public sealed record Uc50PublishTafsirCommand(Guid TafsirId);

    /// <summary>UC-50 Publish Tafsir. Only an approved tafsir can be published.</summary>
    public sealed class Uc50PublishTafsirHandler : ICommandHandler<Uc50PublishTafsirCommand, TafsirAdminDto>
    {
        private readonly ITafsirRepository _tafsirs;
        private readonly IUnitOfWork _unitOfWork;
        private readonly TimeProvider _timeProvider;

        public Uc50PublishTafsirHandler(ITafsirRepository tafsirs, IUnitOfWork unitOfWork, TimeProvider timeProvider)
        {
            _tafsirs = tafsirs;
            _unitOfWork = unitOfWork;
            _timeProvider = timeProvider;
        }

        public async Task<TafsirAdminDto> HandleAsync(Uc50PublishTafsirCommand command, CancellationToken cancellationToken)
        {
            var tafsir = await TafsirRules.RequireAsync(_tafsirs, command.TafsirId, cancellationToken);

            tafsir.Publish(_timeProvider.GetUtcNow().UtcDateTime);
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            return TafsirAdminDto.From(tafsir);
        }
    }
}
