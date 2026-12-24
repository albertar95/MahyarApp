using Mahyar.Application.Search;
using Xunit;

namespace Mahyar.Application.Tests.Search
{
    public class TextNormalizerTests
    {
        [Fact]
        public void Tashkeel_and_quranic_marks_are_removed() =>
            Assert.Equal("بسم الله الرحمن الرحیم", TextNormalizer.Normalize("بِسۡمِ ٱللَّهِ ٱلرَّحۡمَٰنِ ٱلرَّحِيمِ"));

        [Fact]
        public void Arabic_and_persian_forms_become_one() =>
            Assert.Equal(TextNormalizer.Normalize("كتاب علي"), TextNormalizer.Normalize("کتاب علی"));

        [Fact]
        public void Alef_forms_become_one() =>
            Assert.Equal("ااا ااا", TextNormalizer.Normalize("أإآ ٱاا"));

        [Fact]
        public void Latin_letters_are_lower_case() => Assert.Equal("abc 1", TextNormalizer.Normalize("AbC 1"));

        [Fact]
        public void Digits_become_ascii() =>
            Assert.Equal("12 34", TextNormalizer.Normalize("١٢ ۳۴"));

        [Fact]
        public void Tatweel_and_zero_width_are_removed_and_zwnj_separates()
        {
            Assert.Equal("الله", TextNormalizer.Normalize("اللـــه"));
            Assert.Equal("می روم", TextNormalizer.Normalize("می\u200Cروم"));
            Assert.Equal("ab", TextNormalizer.Normalize("a\u200Bb"));
        }

        [Fact]
        public void Spaces_are_collapsed_and_trimmed() =>
            Assert.Equal("a b c", TextNormalizer.Normalize("  a \t b\n\nc  "));

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        public void Empty_text_stays_empty(string? text) => Assert.Equal(string.Empty, TextNormalizer.Normalize(text));

        [Fact]
        public void Words_keep_only_letters_and_digits() =>
            Assert.Equal(new[] { "الله", "اکبر", "12" }, TextNormalizer.Words("«اللَّه» اكبر! 12"));

        [Fact]
        public void Words_split_on_punctuation_like_the_word_breaker() =>
            Assert.Equal(new[] { "don", "t", "well", "known" }, TextNormalizer.Words("don't well-known"));

        [Fact]
        public void Presentation_forms_become_plain_letters() =>
            Assert.Equal(TextNormalizer.Normalize("الله"), TextNormalizer.Normalize("\uFDF2"));
    }
}
