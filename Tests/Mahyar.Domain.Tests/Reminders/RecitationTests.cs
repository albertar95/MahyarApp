using System;
using Mahyar.Domain.Recitations;
using Mahyar.Domain.SharedKernel;
using Xunit;

namespace Mahyar.Domain.Tests.Reminders
{
    public class RecitationTests
    {
        private static readonly DateTime Now = new(2026, 12, 27, 0, 0, 0, DateTimeKind.Utc);

        private static Recitation Register(string template = "https://audio.example/{surah3}{verse3}.mp3") =>
            Recitation.Register(RecitationId.New(), " Reciter ", template, "Source", "https://source.example", "Personal use", Now);

        [Fact]
        public void Register_trims_and_starts_active()
        {
            var recitation = Register();

            Assert.Equal("Reciter", recitation.ReciterName);
            Assert.True(recitation.IsActive);
        }

        [Fact]
        public void The_address_of_a_verse_is_built_from_the_template()
        {
            var verse = VerseReference.Create(2, 255);

            Assert.Equal("https://audio.example/002255.mp3", Register().AudioUrl(verse));
            Assert.Equal("https://a.example/2/255", Register("https://a.example/{surah}/{verse}").AudioUrl(verse));
        }

        [Theory]
        [InlineData("http://audio.example/{surah}/{verse}.mp3")]
        [InlineData("https://audio.example/{surah}.mp3")]
        [InlineData("https://audio.example/{verse}.mp3")]
        [InlineData("https://audio.example/{surah}/{verse}/{other}.mp3")]
        [InlineData("audio/{surah}/{verse}.mp3")]
        [InlineData("")]
        [InlineData("https://127.{surah}.{verse}.1/a.mp3")]
        [InlineData("https://example.com:{verse}/{surah}.mp3")]
        [InlineData("https://trusted.org@evil.example/{surah}/{verse}")]
        [InlineData("https://localhost/{surah}/{verse}")]
        [InlineData("https://10.0.0.1/{surah}/{verse}")]
        [InlineData("https://example.com:8443/{surah}/{verse}")]
        [InlineData("https://intranet/{surah}/{verse}")]
        [InlineData("https://good.example\\@evil.example/{surah}/{verse}")]
        public void A_bad_template_is_refused(string template) =>
            Assert.Throws<ArgumentException>(() => Register(template));

        [Fact]
        public void Source_and_licence_are_required()
        {
            Assert.Throws<ArgumentException>(() =>
                Recitation.Register(RecitationId.New(), "R", "https://a.example/{surah}/{verse}", "S", "http://source.example", "note", Now));
            Assert.Throws<ArgumentException>(() =>
                Recitation.Register(RecitationId.New(), "R", "https://a.example/{surah}/{verse}", "S", "https://source.example", " ", Now));
            Assert.Throws<ArgumentException>(() =>
                Recitation.Register(RecitationId.New(), "", "https://a.example/{surah}/{verse}", "S", "https://source.example", "note", Now));
        }

        [Fact]
        public void A_recitation_can_be_taken_out_of_use()
        {
            var recitation = Register();

            recitation.SetActive(false);
            Assert.False(recitation.IsActive);
            recitation.SetActive(true);
            Assert.True(recitation.IsActive);
        }
    }
}
