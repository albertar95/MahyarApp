using Mahyar.Application.QuranContent;
using Mahyar.Domain.QuranContent;
using Mahyar.Domain.QuranContent.Services;
using Mahyar.Domain.Reading.Services;
using Mahyar.Domain.SharedKernel;
using Mahyar.Persistence.Tests.Fakes;
using Mahyar.Persistence.QuranContent;
using Microsoft.EntityFrameworkCore;

namespace Mahyar.Persistence.Tests.QuranContent
{
    public class QuranPersistenceTests
    {
        private static readonly QuranImportService ImportService = new QuranImportService();

        private static MahyarDbContext CreateContext(string databaseName)
        {
            var options = new DbContextOptionsBuilder<MahyarDbContext>()
                .UseInMemoryDatabase(databaseName)
                .Options;

            return new MahyarDbContext(options);
        }

        private static List<VerseImportData> Verses(int count) =>
            Enumerable.Range(1, count)
                .Select(number => new VerseImportData(number, $"placeholder {number}", 1, 1, 1, 1))
                .ToList();

        /// <summary>Surah 1 (Al-Fatiha) with 7 verses, built through the domain import service.</summary>
        private static Surah BuildSurah1() =>
            ImportService.CreateSurah(new SurahImportData(
                1, "Arabic-1", "Al-Fatiha", "The Opening", RevelationType.Meccan, 5, Verses(7)));

        /// <summary>Surah 112 (Al-Ikhlas) with 4 verses, built through the domain import service.</summary>
        private static Surah BuildSurah112() =>
            ImportService.CreateSurah(new SurahImportData(
                112, "Arabic-112", "Al-Ikhlas", "The Sincerity", RevelationType.Meccan, 22, Verses(4)));

        /// <summary>Saves the given Surahs into a new in-memory database and returns its name.</summary>
        private static async Task<string> SeedAsync(params Surah[] surahs)
        {
            var databaseName = Guid.NewGuid().ToString();
            using var context = CreateContext(databaseName);
            var unitOfWork = new UnitOfWork(context, new FakeDomainEventDispatcher());
            var repository = new SurahRepository(context);

            foreach (var surah in surahs)
                repository.Add(surah);

            await unitOfWork.SaveChangesAsync(CancellationToken.None);
            return databaseName;
        }

        [Fact]
        public void Model_maps_Surah_Verse_and_QuranImportRecord_to_the_quran_schema()
        {
            // Only the model is read: no connection to SQL Server is opened.
            var options = new DbContextOptionsBuilder<MahyarDbContext>()
                .UseSqlServer("Server=.;Database=ModelOnly;Trusted_Connection=True")
                .Options;

            using var context = new MahyarDbContext(options);
            var model = context.Model;

            foreach (var type in new[] { typeof(Surah), typeof(Verse), typeof(QuranImportRecord) })
            {
                var entityType = model.FindEntityType(type);

                Assert.NotNull(entityType);
                Assert.Equal("quran", entityType!.GetSchema());
            }
        }

        [Fact]
        public async Task SurahRepository_saved_surah_1_exists_and_surah_2_does_not()
        {
            var databaseName = await SeedAsync(BuildSurah1());

            // A separate context, so the answer comes from the store and not from the change tracker.
            using var readContext = CreateContext(databaseName);
            var repository = new SurahRepository(readContext);

            Assert.True(await repository.ExistsAsync(SurahNumber.Create(1), CancellationToken.None));
            Assert.False(await repository.ExistsAsync(SurahNumber.Create(2), CancellationToken.None));
        }

        [Fact]
        public async Task QuranImportLog_record_round_trips_unchanged()
        {
            var databaseName = Guid.NewGuid().ToString();
            var record = new QuranImportRecord(
                Guid.NewGuid(),
                "unit-test-source",
                "v1",
                new string('a', 64),
                2,
                11,
                new DateTime(2026, 11, 16, 10, 0, 0, DateTimeKind.Utc));

            using (var writeContext = CreateContext(databaseName))
            {
                new QuranImportLog(writeContext).Add(record);
                await new UnitOfWork(writeContext, new FakeDomainEventDispatcher())
                    .SaveChangesAsync(CancellationToken.None);
            }

            using var readContext = CreateContext(databaseName);
            var loaded = await readContext.QuranImportRecords
                .AsNoTracking()
                .SingleAsync(CancellationToken.None);

            Assert.Equal(record, loaded);
        }

        [Fact]
        public async Task ListSurahsAsync_returns_both_surahs_ordered_by_number_with_their_verse_counts()
        {
            // Saved in reverse order, so the ordering is not just the insertion order.
            var databaseName = await SeedAsync(BuildSurah112(), BuildSurah1());

            using var readContext = CreateContext(databaseName);
            var queries = new QuranReadQueries(readContext);

            var list = await queries.ListSurahsAsync(CancellationToken.None);

            Assert.Collection(
                list,
                first =>
                {
                    Assert.Equal(1, first.Number);
                    Assert.Equal(7, first.NumberOfVerses);
                },
                second =>
                {
                    Assert.Equal(112, second.Number);
                    Assert.Equal(4, second.NumberOfVerses);
                });
        }

        [Fact]
        public async Task GetSurahAsync_1_returns_its_7_verses_ordered_from_1_to_7()
        {
            var databaseName = await SeedAsync(BuildSurah112(), BuildSurah1());

            using var readContext = CreateContext(databaseName);
            var queries = new QuranReadQueries(readContext);

            var detail = await queries.GetSurahAsync(SurahNumber.Create(1), CancellationToken.None);

            Assert.NotNull(detail);
            Assert.Equal(1, detail!.Surah.Number);
            Assert.Equal(Enumerable.Range(1, 7).ToArray(), detail.Verses.Select(verse => verse.Verse).ToArray());
        }

        [Fact]
        public async Task GetSurahAsync_2_returns_null_when_the_surah_is_not_stored()
        {
            var databaseName = await SeedAsync(BuildSurah1(), BuildSurah112());

            using var readContext = CreateContext(databaseName);
            var queries = new QuranReadQueries(readContext);

            Assert.Null(await queries.GetSurahAsync(SurahNumber.Create(2), CancellationToken.None));
        }

        [Fact]
        public async Task GetVerseAsync_1_7_has_empty_translations_and_the_surah_transliterated_name()
        {
            var databaseName = await SeedAsync(BuildSurah1(), BuildSurah112());

            using var readContext = CreateContext(databaseName);
            var queries = new QuranReadQueries(readContext);

            var detail = await queries.GetVerseAsync(VerseReference.Create(1, 7), CancellationToken.None);

            Assert.NotNull(detail);
            Assert.Equal(1, detail!.Verse.Surah);
            Assert.Equal(7, detail.Verse.Verse);
            Assert.Equal("Al-Fatiha", detail.SurahTransliteratedName);
            Assert.Empty(detail.Translations);
        }

        [Fact]
        public async Task GetVerseAsync_112_5_returns_null_because_that_verse_does_not_exist()
        {
            var databaseName = await SeedAsync(BuildSurah1(), BuildSurah112());

            using var readContext = CreateContext(databaseName);
            var queries = new QuranReadQueries(readContext);

            Assert.Null(await queries.GetVerseAsync(VerseReference.Create(112, 5), CancellationToken.None));
        }

        [Fact]
        public async Task QuranStructure_counts_verses()
        {
            var databaseName = await SeedAsync(BuildSurah1(), BuildSurah112());

            using var readContext = CreateContext(databaseName);
            IQuranStructure structure = new QuranStructure(readContext);

            Assert.Equal(7, structure.VerseCount(SurahNumber.Create(1)));
            Assert.Equal(4, structure.VerseCount(SurahNumber.Create(112)));
            Assert.Equal(0, structure.VerseCount(SurahNumber.Create(2)));
        }
    }
}
