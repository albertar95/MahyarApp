using Mahyar.Application.Common;
using Mahyar.Application.QuranContent;
using Mahyar.Application.Tests.Fakes;
using Mahyar.Application.Tests.QuranContent;
using Mahyar.Application.Translations;
using Mahyar.Domain.QuranContent;
using Mahyar.Domain.SharedKernel;

namespace Mahyar.Application.Tests.Translations
{
    /// <summary>Import, review (UC-51) and publication (UC-49) of translations, with in-memory fakes.</summary>
    public class TranslationHandlerTests
    {
        private static readonly Guid Author = Guid.NewGuid();
        private static readonly Guid Reviewer = Guid.NewGuid();

        private readonly List<string> _calls = new();
        private readonly FakeUnitOfWork _unitOfWork;
        private readonly FakeTranslationRepository _translations = new();
        private readonly FakeVerseStore _store = new();
        private readonly FakeQuranReadQueries _quran = new() { Surahs = FullQuran() };

        public TranslationHandlerTests()
        {
            _unitOfWork = new FakeUnitOfWork(_calls);
        }

        // 114 surahs with 6236 verses in total: 113 surahs of 54 verses and one of 134
        private static IReadOnlyList<SurahSummaryDto> FullQuran() =>
            Enumerable.Range(1, 114).Select(n => FakeQuranReadQueries.CreateSurahSummary(n, n == 114 ? 134 : 54)).ToList();

        private static List<TranslationTextDto> AllVerses(IEnumerable<SurahSummaryDto> surahs) =>
            surahs.SelectMany(s => Enumerable.Range(1, s.NumberOfVerses).Select(v => new TranslationTextDto(s.Number, v, $"t {s.Number}:{v}", null))).ToList();

        private ImportTranslationCommand Command(List<TranslationTextDto>? verses = null, string version = "v1") =>
            new(Author, "fa", "Persian", "Rowad", "QuranEnc", "https://quranenc.com", version, verses ?? AllVerses(_quran.Surahs));

        private Task<TranslationAdminDto> ImportAsync(ImportTranslationCommand command) =>
            new ImportTranslationHandler(_translations, _store, _quran, _unitOfWork, TimeProvider.System)
                .HandleAsync(command, CancellationToken.None);

        private Task<TranslationAdminDto> ReviewAsync(Guid by, Guid id, bool approve, string? notes = null) =>
            new Uc51ReviewTranslationHandler(_translations, _unitOfWork, TimeProvider.System)
                .HandleAsync(new Uc51ReviewTranslationCommand(by, id, approve, notes), CancellationToken.None);

        private Task<TranslationAdminDto> PublishAsync(Guid id) =>
            new Uc49PublishTranslationHandler(_translations, _unitOfWork, TimeProvider.System)
                .HandleAsync(new Uc49PublishTranslationCommand(id), CancellationToken.None);

        [Fact]
        public async Task Import_stores_every_verse_and_waits_for_review()
        {
            var result = await ImportAsync(Command());

            Assert.Equal(TranslationStatus.InReview, result.Status);
            Assert.Equal(Author, result.SubmittedBy);
            Assert.Equal(QuranTotals.Verses, _store.Count);
            Assert.Single(_calls);
        }

        [Fact]
        public async Task Import_before_the_quran_text_is_a_conflict()
        {
            _quran.Surahs = Array.Empty<SurahSummaryDto>();

            var error = await Assert.ThrowsAsync<ConflictException>(() => ImportAsync(Command(new List<TranslationTextDto>())));

            Assert.Equal("content.quran_not_imported", error.Code);
        }

        [Fact]
        public async Task Import_rejects_missing_duplicate_unknown_and_empty_verses()
        {
            var verses = AllVerses(_quran.Surahs);

            var missing = verses.Take(verses.Count - 1).ToList();
            Assert.Equal("translation.incomplete", (await Assert.ThrowsAsync<ValidationException>(() => ImportAsync(Command(missing)))).Code);

            var duplicate = verses.ToList();
            duplicate[1] = duplicate[0];
            Assert.Equal("translation.duplicate_verse", (await Assert.ThrowsAsync<ValidationException>(() => ImportAsync(Command(duplicate)))).Code);

            var unknown = verses.ToList();
            unknown[0] = new TranslationTextDto(1, 55, "x", null);
            Assert.Equal("translation.unknown_verse", (await Assert.ThrowsAsync<ValidationException>(() => ImportAsync(Command(unknown)))).Code);

            var empty = verses.ToList();
            empty[0] = empty[0] with { Text = " " };
            Assert.Equal("translation.invalid_text", (await Assert.ThrowsAsync<ValidationException>(() => ImportAsync(Command(empty)))).Code);

            Assert.Equal(0, _store.Count);
            Assert.Empty(_calls);
        }

        [Fact]
        public async Task The_same_version_cannot_be_imported_twice_but_a_new_version_can()
        {
            await ImportAsync(Command());

            var error = await Assert.ThrowsAsync<ConflictException>(() => ImportAsync(Command()));
            Assert.Equal("translation.already_imported", error.Code);

            await ImportAsync(Command(version: "v2"));
        }

        [Fact]
        public async Task Two_person_flow_reaches_publication()
        {
            var id = (await ImportAsync(Command())).Id;

            await Assert.ThrowsAsync<InvalidOperationException>(() => PublishAsync(id));
            await Assert.ThrowsAsync<InvalidOperationException>(() => ReviewAsync(Author, id, true));
            await ReviewAsync(Reviewer, id, true, "ok");
            var published = await PublishAsync(id);

            Assert.Equal(TranslationStatus.Published, published.Status);
            Assert.Equal(Reviewer, published.ReviewedBy);
        }

        [Fact]
        public async Task Rejection_needs_notes_and_a_missing_translation_is_not_found()
        {
            var id = (await ImportAsync(Command())).Id;

            await Assert.ThrowsAsync<ArgumentException>(() => ReviewAsync(Reviewer, id, false));
            Assert.Equal(TranslationStatus.Rejected, (await ReviewAsync(Reviewer, id, false, "typos")).Status);
            await Assert.ThrowsAsync<NotFoundException>(() => PublishAsync(Guid.NewGuid()));
        }

        [Fact]
        public async Task An_unpublished_translation_is_not_found_for_readers()
        {
            var queries = new FakeTranslationQueries();
            var handlers = new TranslationReadHandlers(queries);

            var error = await Assert.ThrowsAsync<NotFoundException>(() =>
                handlers.HandleAsync(new ViewTranslationSurahQuery(Guid.NewGuid(), 1), CancellationToken.None));

            Assert.Equal("translation.not_found", error.Code);
        }
    }

    internal sealed class FakeTranslationRepository : ITranslationRepository
    {
        private readonly List<Translation> _items = new();

        public Task<Translation?> GetByIdAsync(TranslationId id, CancellationToken cancellationToken) =>
            Task.FromResult(_items.FirstOrDefault(t => t.Id == id));

        public Task<bool> ExistsAsync(Language language, string sourceName, string version, CancellationToken cancellationToken) =>
            Task.FromResult(_items.Any(t => t.Language == language && t.SourceName == sourceName && t.Version == version));

        public void Add(Translation translation) => _items.Add(translation);
    }

    internal sealed class FakeVerseStore : ITranslationVerseStore
    {
        public int Count { get; private set; }

        public void AddRange(TranslationId id, IReadOnlyList<TranslationTextDto> verses) => Count += verses.Count;
    }

    internal sealed class FakeTranslationQueries : ITranslationQueries
    {
        public Task<IReadOnlyList<TranslationInfoDto>> ListPublishedAsync(CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<TranslationInfoDto>>(Array.Empty<TranslationInfoDto>());

        public Task<IReadOnlyList<TranslationAdminDto>> ListAllAsync(CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<TranslationAdminDto>>(Array.Empty<TranslationAdminDto>());

        public Task<TranslationInfoDto?> GetPublishedAsync(TranslationId id, CancellationToken cancellationToken) =>
            Task.FromResult<TranslationInfoDto?>(null);

        public Task<TranslationTextDto?> GetVerseTextAsync(TranslationId id, VerseReference reference, CancellationToken cancellationToken) =>
            Task.FromResult<TranslationTextDto?>(null);

        public Task<IReadOnlyList<TranslationTextDto>> GetSurahTextsAsync(TranslationId id, SurahNumber surah, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<TranslationTextDto>>(Array.Empty<TranslationTextDto>());
    }
}
