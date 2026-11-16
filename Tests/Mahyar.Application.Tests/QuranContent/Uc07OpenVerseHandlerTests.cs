using Mahyar.Application.Common;
using Mahyar.Application.QuranContent;
using Mahyar.Application.QuranContent.Uc07OpenVerse;

namespace Mahyar.Application.Tests.QuranContent
{
    public class Uc07OpenVerseHandlerTests
    {
        private readonly FakeQuranReadQueries _queries = new FakeQuranReadQueries();
        private readonly Uc07OpenVerseHandler _handler;

        public Uc07OpenVerseHandlerTests()
        {
            _handler = new Uc07OpenVerseHandler(_queries);
        }

        [Fact]
        public async Task Open_verse_found_returns_the_verse_detail()
        {
            _queries.Verse = FakeQuranReadQueries.CreateVerseDetail(2, 255);

            var result = await _handler.HandleAsync(new Uc07OpenVerseQuery(2, 255), CancellationToken.None);

            Assert.Equal(2, result.Verse.Surah);
            Assert.Equal(255, result.Verse.Verse);
            Assert.Equal(2, _queries.LastVerseReference?.Surah.Value);
            Assert.Equal(255, _queries.LastVerseReference?.Verse.Value);
        }

        [Fact]
        public async Task Open_verse_missing_throws_NotFoundException_with_verse_not_found_code()
        {
            _queries.Verse = FakeQuranReadQueries.CreateVerseDetail(2, 255);

            var ex = await Assert.ThrowsAsync<NotFoundException>(
                () => _handler.HandleAsync(new Uc07OpenVerseQuery(2, 256), CancellationToken.None));

            Assert.Equal("quran.verse_not_found", ex.Code);
            Assert.Equal(1, _queries.GetVerseCalls);
        }

        [Fact]
        public async Task Open_verse_zero_verse_number_throws_ArgumentException_without_calling_the_port()
        {
            await Assert.ThrowsAnyAsync<ArgumentException>(
                () => _handler.HandleAsync(new Uc07OpenVerseQuery(1, 0), CancellationToken.None));

            Assert.Equal(0, _queries.GetVerseCalls);
        }

        [Fact]
        public async Task Open_verse_zero_surah_number_throws_ArgumentException_without_calling_the_port()
        {
            await Assert.ThrowsAnyAsync<ArgumentException>(
                () => _handler.HandleAsync(new Uc07OpenVerseQuery(0, 1), CancellationToken.None));

            Assert.Equal(0, _queries.GetVerseCalls);
        }
    }
}
