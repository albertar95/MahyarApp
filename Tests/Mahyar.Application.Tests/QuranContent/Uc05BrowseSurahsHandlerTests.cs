using Mahyar.Application.Common;
using Mahyar.Application.QuranContent;
using Mahyar.Application.QuranContent.Uc05BrowseSurahs;

namespace Mahyar.Application.Tests.QuranContent
{
    public class Uc05BrowseSurahsHandlerTests
    {
        private readonly FakeQuranReadQueries _queries = new FakeQuranReadQueries();
        private readonly Uc05BrowseSurahsHandler _handler;

        public Uc05BrowseSurahsHandlerTests()
        {
            _handler = new Uc05BrowseSurahsHandler(_queries);
        }

        [Fact]
        public async Task Browse_returns_the_surah_list_from_the_port()
        {
            _queries.Surahs = new[]
            {
                FakeQuranReadQueries.CreateSurahSummary(1, 7),
                FakeQuranReadQueries.CreateSurahSummary(2, 286)
            };

            var result = await _handler.HandleAsync(new Uc05BrowseSurahsQuery(), CancellationToken.None);

            Assert.Equal(2, result.Surahs.Count);
            Assert.Equal(1, result.Surahs[0].Number);
            Assert.Equal(286, result.Surahs[1].NumberOfVerses);
            Assert.Equal(1, _queries.ListCalls);
        }

        [Fact]
        public async Task Browse_with_no_surahs_throws_NotFoundException_with_content_unavailable_code()
        {
            _queries.Surahs = Array.Empty<SurahSummaryDto>();

            var ex = await Assert.ThrowsAsync<NotFoundException>(
                () => _handler.HandleAsync(new Uc05BrowseSurahsQuery(), CancellationToken.None));

            Assert.Equal("quran.content_unavailable", ex.Code);
        }
    }
}
