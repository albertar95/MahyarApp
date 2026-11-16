using System;
using Mahyar.Domain.Common;
using Mahyar.Domain.PersonalStudy.Events;
using Mahyar.Domain.SharedKernel;

namespace Mahyar.Domain.PersonalStudy
{
    /// <summary>
    /// UC-19 — a highlighted part of a verse. Offsets are character positions in the verse
    /// text; checking them against the verse length is done by the application layer,
    /// which holds the text. Removing a highlight is a repository delete, not a domain event.
    /// </summary>
    public sealed class Highlight : AggregateRoot<HighlightId>
    {
        public UserId UserId { get; private set; }
        public VerseReference Verse { get; private set; }
        public int StartOffset { get; private set; }
        public int EndOffset { get; private set; }
        public HighlightColor Color { get; private set; }
        public DateTime CreatedAtUtc { get; private set; }

        // EF Core materialisation only.
        private Highlight()
            : base(default)
        {
            Verse = null!;
        }

        private Highlight(
            HighlightId id,
            UserId userId,
            VerseReference verse,
            int startOffset,
            int endOffset,
            HighlightColor color,
            DateTime createdAtUtc)
            : base(id)
        {
            UserId = userId;
            Verse = verse;
            StartOffset = startOffset;
            EndOffset = endOffset;
            Color = color;
            CreatedAtUtc = createdAtUtc;
        }

        /// <summary>UC-19 — Highlight Verse.</summary>
        public static Highlight Create(
            HighlightId id,
            UserId userId,
            VerseReference verse,
            int startOffset,
            int endOffset,
            HighlightColor color,
            DateTime createdAtUtc)
        {
            if (startOffset < 0 || endOffset <= startOffset)
                throw new ArgumentException("The highlight range is not valid.");

            var highlight = new Highlight(id, userId, verse, startOffset, endOffset, color, createdAtUtc);

            highlight.RaiseDomainEvent(new VerseHighlighted(id, userId, verse));

            return highlight;
        }

        /// <summary>UC-19 — changes the colour of an existing highlight.</summary>
        public void ChangeColor(HighlightColor color)
        {
            Color = color;

            RaiseDomainEvent(new HighlightUpdated(Id));
        }
    }
}
