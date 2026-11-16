using Mahyar.Application.Common;
using Mahyar.Application.QuranContent.Uc48ImportQuranContent;
using Mahyar.Application.Tests.Fakes;
using Mahyar.Domain.QuranContent;
using Mahyar.Domain.QuranContent.Services;

namespace Mahyar.Application.Tests.QuranContent
{
    public class Uc48ImportQuranContentHandlerTests
    {
        private static readonly DateTimeOffset FixedNow = new DateTimeOffset(2026, 11, 16, 9, 30, 0, TimeSpan.Zero);

        private readonly List<string> _calls = new List<string>();
        private readonly FakeUnitOfWork _unitOfWork;
        private readonly FakeQuranImportLog _importLog = new FakeQuranImportLog();

        public Uc48ImportQuranContentHandlerTests()
        {
            _unitOfWork = new FakeUnitOfWork(_calls);
        }

        private Uc48ImportQuranContentHandler Build(FakeSurahRepository surahs) =>
            new Uc48ImportQuranContentHandler(surahs, _importLog, _unitOfWork, new QuranImportService(), new FixedTimeProvider(FixedNow));

        private static SurahImportData MakeSurah(int number, int verseCount, string textPrefix = "text")
        {
            var verses = Enumerable.Range(1, verseCount)
                .Select(n => new VerseImportData(n, $"{textPrefix} {number}:{n}", 1, 1, 1, 1))
                .ToList();

            return new SurahImportData(number, "Arabic name", "Transliterated name", "Meaning", RevelationType.Meccan, 5, verses);
        }

        private static SurahImportData WithVerseText(SurahImportData surah, int verseNumber, string text) =>
            surah with
            {
                Verses = surah.Verses
                    .Select(verse => verse.VerseNumber == verseNumber ? verse with { ArabicText = text } : verse)
                    .ToList()
            };

        private static Uc48ImportQuranContentCommand Command(params SurahImportData[] surahs) =>
            new Uc48ImportQuranContentCommand("test-source", "v1", surahs);

        [Fact]
        public async Task Happy_path_returns_surah_count_verse_count_and_a_checksum()
        {
            var handler = Build(new FakeSurahRepository());

            var result = await handler.HandleAsync(Command(MakeSurah(1, 7), MakeSurah(3, 3)), CancellationToken.None);

            Assert.Equal(2, result.SurahCount);
            Assert.Equal(10, result.VerseCount);
            Assert.NotEqual(Guid.Empty, result.ImportId);
            Assert.Equal(64, result.Checksum.Length);
        }

        [Fact]
        public async Task Happy_path_adds_each_surah_and_one_import_record_then_saves_once()
        {
            var surahs = new FakeSurahRepository();
            var handler = Build(surahs);

            var result = await handler.HandleAsync(Command(MakeSurah(1, 7), MakeSurah(3, 3)), CancellationToken.None);

            Assert.Equal(2, surahs.Added.Count);
            var record = Assert.Single(_importLog.Added);
            Assert.Equal(result.ImportId, record.Id);
            Assert.Equal(1, _calls.Count(call => call == "SaveChanges"));
        }

        [Fact]
        public async Task Import_record_holds_source_version_checksum_counts_and_the_time_from_the_provider()
        {
            var handler = Build(new FakeSurahRepository());

            var result = await handler.HandleAsync(Command(MakeSurah(1, 7), MakeSurah(3, 3)), CancellationToken.None);

            var record = Assert.Single(_importLog.Added);
            Assert.Equal("test-source", record.Source);
            Assert.Equal("v1", record.Version);
            Assert.Equal(result.Checksum, record.Checksum);
            Assert.Equal(2, record.SurahCount);
            Assert.Equal(10, record.VerseCount);
            Assert.Equal(FixedNow.UtcDateTime, record.ImportedAtUtc);
        }

        [Fact]
        public async Task Checksum_is_64_lowercase_hex_characters()
        {
            var handler = Build(new FakeSurahRepository());

            var result = await handler.HandleAsync(Command(MakeSurah(1, 7)), CancellationToken.None);

            Assert.Matches("^[0-9a-f]{64}$", result.Checksum);
        }

        [Fact]
        public async Task Checksum_is_identical_for_the_same_data_given_in_a_different_order()
        {
            var first = await Build(new FakeSurahRepository())
                .HandleAsync(Command(MakeSurah(1, 7), MakeSurah(3, 3)), CancellationToken.None);

            var second = await Build(new FakeSurahRepository())
                .HandleAsync(Command(MakeSurah(3, 3), MakeSurah(1, 7)), CancellationToken.None);

            Assert.Equal(first.Checksum, second.Checksum);
        }

        [Fact]
        public async Task Checksum_differs_when_one_verse_text_differs()
        {
            var original = await Build(new FakeSurahRepository())
                .HandleAsync(Command(MakeSurah(1, 7), MakeSurah(3, 3)), CancellationToken.None);

            var changed = await Build(new FakeSurahRepository())
                .HandleAsync(Command(WithVerseText(MakeSurah(1, 7), 2, "changed text"), MakeSurah(3, 3)), CancellationToken.None);

            Assert.NotEqual(original.Checksum, changed.Checksum);
        }

        [Theory]
        [InlineData(" ", "v1")]
        [InlineData("test-source", "")]
        [InlineData("test-source", " ")]
        public async Task Blank_source_or_version_throws_ValidationException_and_adds_nothing(string source, string version)
        {
            var surahs = new FakeSurahRepository();
            var handler = Build(surahs);

            var ex = await Assert.ThrowsAsync<ValidationException>(
                () => handler.HandleAsync(new Uc48ImportQuranContentCommand(source, version, new[] { MakeSurah(1, 7) }), CancellationToken.None));

            Assert.Equal("content.source_required", ex.Code);
            Assert.Empty(surahs.Added);
            Assert.DoesNotContain("SaveChanges", _calls);
        }

        [Fact]
        public async Task Empty_dataset_throws_ValidationException_and_adds_nothing()
        {
            var surahs = new FakeSurahRepository();
            var handler = Build(surahs);

            var ex = await Assert.ThrowsAsync<ValidationException>(
                () => handler.HandleAsync(Command(), CancellationToken.None));

            Assert.Equal("content.empty_dataset", ex.Code);
            Assert.Empty(surahs.Added);
            Assert.DoesNotContain("SaveChanges", _calls);
        }

        [Fact]
        public async Task Duplicate_surah_number_throws_ValidationException_and_adds_nothing()
        {
            var surahs = new FakeSurahRepository();
            var handler = Build(surahs);

            var ex = await Assert.ThrowsAsync<ValidationException>(
                () => handler.HandleAsync(Command(MakeSurah(1, 7), MakeSurah(1, 7)), CancellationToken.None));

            Assert.Equal("content.duplicate_surah", ex.Code);
            Assert.Empty(surahs.Added);
            Assert.DoesNotContain("SaveChanges", _calls);
        }

        [Fact]
        public async Task Existing_surah_throws_ConflictException_and_nothing_is_added_or_saved()
        {
            var surahs = new FakeSurahRepository(new[] { 3 });
            var handler = Build(surahs);

            var ex = await Assert.ThrowsAsync<ConflictException>(
                () => handler.HandleAsync(Command(MakeSurah(1, 7), MakeSurah(3, 3)), CancellationToken.None));

            Assert.Equal("content.already_imported", ex.Code);
            Assert.Empty(surahs.Added);
            Assert.Empty(_importLog.Added);
            Assert.DoesNotContain("SaveChanges", _calls);
        }

        [Fact]
        public async Task Invalid_verse_numbering_throws_ArgumentException_and_nothing_is_added_or_saved()
        {
            var surahs = new FakeSurahRepository();
            var handler = Build(surahs);
            var badVerses = new[]
            {
                new VerseImportData(1, "first", 1, 1, 1, 1),
                new VerseImportData(3, "third", 1, 1, 1, 1)
            };
            var badSurah = new SurahImportData(2, "Arabic name", "Transliterated name", "Meaning", RevelationType.Medinan, null, badVerses);

            await Assert.ThrowsAsync<ArgumentException>(
                () => handler.HandleAsync(Command(MakeSurah(1, 7), badSurah), CancellationToken.None));

            Assert.Empty(surahs.Added);
            Assert.Empty(_importLog.Added);
            Assert.DoesNotContain("SaveChanges", _calls);
        }
    }
}
