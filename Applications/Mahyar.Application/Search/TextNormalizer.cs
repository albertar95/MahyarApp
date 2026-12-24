using System.Text;

namespace Mahyar.Application.Search
{
    /// <summary>
    /// ADR-005: one function for stored text and for typed queries, so that both sides always match.
    /// Removes tashkeel, Quranic marks and tatweel; unifies the forms of yeh, kaf and alef; maps digits to ASCII.
    /// </summary>
    public static class TextNormalizer
    {
        public static string Normalize(string? text)
        {
            if (string.IsNullOrEmpty(text))
                return string.Empty;

            // presentation forms (U+FB50 to U+FEFF) become the plain letters
            text = text.Normalize(NormalizationForm.FormKC);

            var builder = new StringBuilder(text.Length);
            var lastWasSpace = true;

            foreach (var ch in text)
            {
                var mapped = Map(ch);
                if (mapped is null)
                    continue;

                if (mapped == ' ')
                {
                    if (lastWasSpace)
                        continue;

                    lastWasSpace = true;
                }
                else
                {
                    lastWasSpace = false;
                }

                builder.Append(mapped.Value);
            }

            if (builder.Length > 0 && builder[^1] == ' ')
                builder.Length--;

            return builder.ToString();
        }

        /// <summary>
        /// The words of a normalised query. A word is a run of letters, digits and combining marks; anything else
        /// separates words, as it does in the Full-Text word breaker.
        /// </summary>
        public static IReadOnlyList<string> Words(string? text)
        {
            var words = new List<string>();
            var current = new StringBuilder();

            foreach (var ch in Normalize(text))
            {
                if (char.IsLetterOrDigit(ch) || IsMark(ch))
                {
                    current.Append(ch);
                }
                else if (current.Length > 0)
                {
                    words.Add(current.ToString());
                    current.Clear();
                }
            }

            if (current.Length > 0)
                words.Add(current.ToString());

            return words;
        }

        private static bool IsMark(char ch) =>
            char.GetUnicodeCategory(ch) is System.Globalization.UnicodeCategory.NonSpacingMark
                or System.Globalization.UnicodeCategory.SpacingCombiningMark;

        // null = drop the character
        private static char? Map(char ch)
        {
            if (ch is >= '\u0610' and <= '\u061A') return null;      // Quranic marks
            if (ch is >= '\u064B' and <= '\u065F') return null;      // tashkeel
            if (ch == '\u0670') return null;                          // dagger alef
            if (ch == '\u0640') return null;                          // tatweel
            if (ch is >= '\u06D6' and <= '\u06ED') return null;      // Quranic annotation signs
            if (ch is '\u200B' or '\u200D' or '\u200E' or '\u200F' or '\uFEFF') return null;
            if (ch == '\u200C') return ' ';                           // ZWNJ separates words in the search column

            return ch switch
            {
                'ي' or 'ى' => 'ی',
                'ك' => 'ک',
                'أ' or 'إ' or 'آ' or 'ٱ' => 'ا',
                >= '\u0660' and <= '\u0669' => (char)('0' + (ch - '\u0660')),
                >= '\u06F0' and <= '\u06F9' => (char)('0' + (ch - '\u06F0')),
                _ when char.IsWhiteSpace(ch) => ' ',
                _ => char.ToLowerInvariant(ch),
            };
        }
    }
}
