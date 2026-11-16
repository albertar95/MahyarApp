using Mahyar.Application.Common;
using Mahyar.Application.QuranContent;
using Mahyar.Application.QuranContent.Uc06OpenSurah;

namespace Mahyar.Application.Tests.QuranContent
{
    public class Uc06OpenSurahHandlerTests
    {
        private readonly FakeQuranReadQueries _queries = new FakeQuranReadQueries();
        private readonly Uc06OpenSurahHandler _handler;

        public Uc06OpenSurahHandlerTests()
        {
            _handler = new Uc06OpenSurahHandler(_queries);
        }

        [Fact]
        public async Task Open_surah_found_returns_the_surah_with_its_verses()
        {
            _queries.Surah = FakeQuranReadQueries.CreateSurahDetail(1, 7);

            var result = await _handler.HandleAsync(new Uc06OpenSurahQuery(1), CancellationToken.None);

            Assert.Equal(1, result.Surah.Number);
            Assert.Equal(7, result.Verses.Count);
            Assert.Equal(1, _queries.LastSurahNumber?.Value);
        }

        [Fact]
        public async Task Open_surah_missing_throws_NotFoundException_with_surah_not_found_code()
        {
            _queries.Surah = FakeQuranReadQueries.CreateSurahDetail(1, 7);

            var ex = await Assert.ThrowsAsync<NotFoundException>(
                () => _handler.HandleAsync(new Uc06OpenSurahQuery(2), CancellationToken.None));

            Assert.Equal("quran.surah_not_found", ex.Code);
            Assert.Equal(1, _queries.GetSurahCalls);
        }

        [Fact]
        public async Task Open_surah_zero_throws_ArgumentException_from_the_domain_without_calling_the_port()
        {
            await Assert.ThrowsAnyAsync<ArgumentException>(
                () => _handler.HandleAsync(new Uc06OpenSurahQuery(0), CancellationToken.None));

            Assert.Equal(0, _queries.GetSurahCalls);
        }

        [Fact]
        public async Task Open_surah_above_114_throws_ArgumentException_from_the_domain_without_calling_the_port()
        {
            await Assert.ThrowsAnyAsync<ArgumentException>(
                () => _handler.HandleAsync(new Uc06OpenSurahQuery(115), CancellationToken.None));

            Assert.Equal(0, _queries.GetSurahCalls);
        }
    }
}
