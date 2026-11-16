using System;
using Mahyar.Domain.Common;
using Mahyar.Domain.SharedKernel;

namespace Mahyar.Domain.QuranContent
{
    /// <summary>
    /// A single Ayah. Always accessed through its owning <see cref="Surah"/> aggregate;
    /// its identity (<see cref="VerseReference"/>) is what the rest of the domain
    /// (bookmarks, notes, reflections, AI citations, ...) points at.
    /// </summary>
    public sealed class Verse : Entity<VerseReference>
    {
        public string ArabicText { get; private set; }

        public JuzNumber Juz { get; private set; }
        public HizbNumber Hizb { get; private set; }
        public PageNumber Page { get; private set; }
        public RukuNumber Ruku { get; private set; }

        // EF Core materialisation only.
        private Verse()
            : base(default)
        {
            ArabicText = null!;
            Juz = null!;
            Hizb = null!;
            Page = null!;
            Ruku = null!;
        }

        private Verse(
            VerseReference reference,
            string arabicText,
            JuzNumber juz,
            HizbNumber hizb,
            PageNumber page,
            RukuNumber ruku)
            : base(reference)
        {
            ArabicText = arabicText;
            Juz = juz;
            Hizb = hizb;
            Page = page;
            Ruku = ruku;
        }

        internal static Verse Create(
            VerseReference reference,
            string arabicText,
            JuzNumber juz,
            HizbNumber hizb,
            PageNumber page,
            RukuNumber ruku)
        {
            if (string.IsNullOrWhiteSpace(arabicText))
                throw new ArgumentException("Verse text cannot be empty.", nameof(arabicText));

            return new Verse(reference, arabicText, juz, hizb, page, ruku);
        }

        /// <summary>
        /// Canonical Quranic text is corrected only through the administrative content
        /// pipeline (Content Management context), never by regular users.
        /// </summary>
        internal void CorrectText(string arabicText)
        {
            if (string.IsNullOrWhiteSpace(arabicText))
                throw new ArgumentException("Verse text cannot be empty.", nameof(arabicText));

            ArabicText = arabicText;
        }
    }
}
