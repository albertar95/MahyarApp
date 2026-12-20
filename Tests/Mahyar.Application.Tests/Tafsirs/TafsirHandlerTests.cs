using Mahyar.Application.Common;
using Mahyar.Application.QuranContent;
using Mahyar.Application.Tests.Fakes;
using Mahyar.Application.Tests.QuranContent;
using Mahyar.Application.Tafsirs;
using Mahyar.Domain.QuranContent;
using Mahyar.Domain.SharedKernel;

namespace Mahyar.Application.Tests.Tafsirs
{
    /// <summary>Import, review (UC-51) and publication (UC-50) of tafsirs, with in-memory fakes.</summary>
    public class TafsirHandlerTests
    {
        private static readonly Guid Author = Guid.NewGuid();
        private static readonly Guid Reviewer = Guid.NewGuid();

        private readonly List<string> _calls = new();
        private readonly FakeUnitOfWork _unitOfWork;
        private readonly FakeTafsirRepository _tafsirs = new();
        private readonly FakeVerseStore _store = new();
        private readonly FakeQuranReadQueries _quran = new() { Surahs = FullQuran() };

        public TafsirHandlerTests()
        {
            _unitOfWork = new FakeUnitOfWork(_calls);
        }

        // a small Quran: 3 surahs
        private static IReadOnlyList<SurahSummaryDto> FullQuran() =>
            Enumerable.Range(1, 3).Select(n => FakeQuranReadQueries.CreateSurahSummary(n, 4 + n)).ToList();

        private static List<TafsirTextDto> AllVerses(IEnumerable<SurahSummaryDto> surahs) =>
            surahs.SelectMany(s => Enumerable.Range(1, s.NumberOfVerses).Select(v => new TafsirTextDto(s.Number, v, $"t {s.Number}:{v}", null))).ToList();

        private ImportTafsirCommand Command(List<TafsirTextDto>? verses = null, string version = "v1") =>
            new(Author, "fa", "Persian", "Rowad", "QuranEnc", "https://quranenc.com", version, verses ?? AllVerses(_quran.Surahs));

        private Task<TafsirAdminDto> ImportAsync(ImportTafsirCommand command) =>
            new ImportTafsirHandler(_tafsirs, _store, _quran, _unitOfWork, TimeProvider.System)
                .HandleAsync(command, CancellationToken.None);

        private Task<TafsirAdminDto> ReviewAsync(Guid by, Guid id, bool approve, string? notes = null) =>
            new Uc51ReviewTafsirHandler(_tafsirs, _unitOfWork, TimeProvider.System)
                .HandleAsync(new Uc51ReviewTafsirCommand(by, id, approve, notes), CancellationToken.None);

        private Task<TafsirAdminDto> PublishAsync(Guid id) =>
            new Uc50PublishTafsirHandler(_tafsirs, _unitOfWork, TimeProvider.System)
                .HandleAsync(new Uc50PublishTafsirCommand(id), CancellationToken.None);

        [Fact]
        public async Task Import_stores_every_verse_and_waits_for_review()
        {
            var result = await ImportAsync(Command());

            Assert.Equal(TafsirStatus.InReview, result.Status);
            Assert.Equal(Author, result.SubmittedBy);
            Assert.Equal(_quran.Surahs.Sum(s => s.NumberOfVerses), _store.Count);

            // a partial tafsir is allowed
            Assert.Equal(TafsirStatus.InReview, (await ImportAsync(Command(AllVerses(_quran.Surahs).Take(2).ToList(), "v2"))).Status);
            Assert.Single(_calls);
        }

        [Fact]
        public async Task Import_before_the_quran_text_is_a_conflict()
        {
            _quran.Surahs = Array.Empty<SurahSummaryDto>();

            var error = await Assert.ThrowsAsync<ConflictException>(() => ImportAsync(Command(new List<TafsirTextDto>())));

            Assert.Equal("content.quran_not_imported", error.Code);
        }

        [Fact]
        public async Task Import_rejects_no_duplicate_unknown_and_empty_verses()
        {
            var verses = AllVerses(_quran.Surahs);

            var none = new List<TafsirTextDto>();
            Assert.Equal("tafsir.incomplete", (await Assert.ThrowsAsync<ValidationException>(() => ImportAsync(Command(none)))).Code);

            var duplicate = verses.ToList();
            duplicate[1] = duplicate[0];
            Assert.Equal("tafsir.duplicate_verse", (await Assert.ThrowsAsync<ValidationException>(() => ImportAsync(Command(duplicate)))).Code);

            var unknown = verses.ToList();
            unknown[0] = new TafsirTextDto(1, 99, "x", null);
            Assert.Equal("tafsir.unknown_verse", (await Assert.ThrowsAsync<ValidationException>(() => ImportAsync(Command(unknown)))).Code);

            var empty = verses.ToList();
            empty[0] = empty[0] with { Text = " " };
            Assert.Equal("tafsir.invalid_text", (await Assert.ThrowsAsync<ValidationException>(() => ImportAsync(Command(empty)))).Code);

            Assert.Equal(0, _store.Count);
            Assert.Empty(_calls);
        }

        [Fact]
        public async Task The_same_version_cannot_be_imported_twice_but_a_new_version_can()
        {
            await ImportAsync(Command());

            var error = await Assert.ThrowsAsync<ConflictException>(() => ImportAsync(Command()));
            Assert.Equal("tafsir.already_imported", error.Code);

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

            Assert.Equal(TafsirStatus.Published, published.Status);
            Assert.Equal(Reviewer, published.ReviewedBy);
        }

        [Fact]
        public async Task Rejection_needs_notes_and_a_missing_tafsir_is_not_found()
        {
            var id = (await ImportAsync(Command())).Id;

            await Assert.ThrowsAsync<ArgumentException>(() => ReviewAsync(Reviewer, id, false));
            Assert.Equal(TafsirStatus.Rejected, (await ReviewAsync(Reviewer, id, false, "typos")).Status);
            await Assert.ThrowsAsync<NotFoundException>(() => PublishAsync(Guid.NewGuid()));
        }

        [Fact]
        public async Task An_unpublished_tafsir_is_not_found_for_readers()
        {
            var queries = new FakeTafsirQueries();
            var handlers = new TafsirReadHandlers(queries);

            var error = await Assert.ThrowsAsync<NotFoundException>(() =>
                handlers.HandleAsync(new ViewTafsirSurahQuery(Guid.NewGuid(), 1), CancellationToken.None));

            Assert.Equal("tafsir.not_found", error.Code);
        }
    }

    internal sealed class FakeTafsirRepository : ITafsirRepository
    {
        private readonly List<Tafsir> _items = new();

        public Task<Tafsir?> GetByIdAsync(TafsirId id, CancellationToken cancellationToken) =>
            Task.FromResult(_items.FirstOrDefault(t => t.Id == id));

        public Task<bool> ExistsAsync(Language language, string sourceName, string version, CancellationToken cancellationToken) =>
            Task.FromResult(_items.Any(t => t.Language == language && t.SourceName == sourceName && t.Version == version));

        public void Add(Tafsir tafsir) => _items.Add(tafsir);
    }

    internal sealed class FakeVerseStore : ITafsirVerseStore
    {
        public int Count { get; private set; }

        public void AddRange(TafsirId id, IReadOnlyList<TafsirTextDto> verses) => Count += verses.Count;
    }

    internal sealed class FakeTafsirQueries : ITafsirQueries
    {
        public Task<IReadOnlyList<TafsirInfoDto>> ListPublishedAsync(CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<TafsirInfoDto>>(Array.Empty<TafsirInfoDto>());

        public Task<IReadOnlyList<TafsirAdminDto>> ListAllAsync(CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<TafsirAdminDto>>(Array.Empty<TafsirAdminDto>());

        public Task<TafsirInfoDto?> GetPublishedAsync(TafsirId id, CancellationToken cancellationToken) =>
            Task.FromResult<TafsirInfoDto?>(null);

        public Task<TafsirTextDto?> GetVerseTextAsync(TafsirId id, VerseReference reference, CancellationToken cancellationToken) =>
            Task.FromResult<TafsirTextDto?>(null);

        public Task<IReadOnlyList<TafsirTextDto>> GetSurahTextsAsync(TafsirId id, SurahNumber surah, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<TafsirTextDto>>(Array.Empty<TafsirTextDto>());
    }
}
