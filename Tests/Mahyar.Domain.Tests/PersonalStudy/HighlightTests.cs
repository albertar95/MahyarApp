using System;
using Mahyar.Domain.PersonalStudy;
using Mahyar.Domain.PersonalStudy.Events;
using Mahyar.Domain.SharedKernel;
using Xunit;

namespace Mahyar.Domain.Tests.PersonalStudy
{
    public class HighlightTests
    {
        private static readonly DateTime CreatedAt = new(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);

        private static Highlight NewHighlight(int start = 0, int end = 5) =>
            Highlight.Create(
                HighlightId.New(),
                UserId.New(),
                VerseReference.Create(1, 1),
                start,
                end,
                HighlightColor.Yellow,
                CreatedAt);

        [Fact]
        public void Create_RaisesVerseHighlighted_AndStoresRange()
        {
            var highlightId = HighlightId.New();
            var userId = UserId.New();
            var verse = VerseReference.Create(1, 2);

            var highlight = Highlight.Create(highlightId, userId, verse, 3, 9, HighlightColor.Green, CreatedAt);

            Assert.Equal(userId, highlight.UserId);
            Assert.Equal(verse, highlight.Verse);
            Assert.Equal(3, highlight.StartOffset);
            Assert.Equal(9, highlight.EndOffset);
            Assert.Equal(HighlightColor.Green, highlight.Color);
            Assert.Equal(CreatedAt, highlight.CreatedAtUtc);
            var evt = Assert.IsType<VerseHighlighted>(Assert.Single(highlight.DomainEvents));
            Assert.Equal(highlightId, evt.HighlightId);
            Assert.Equal(userId, evt.UserId);
            Assert.Equal(verse, evt.Verse);
        }

        [Fact]
        public void Create_NegativeStartOffset_Throws()
        {
            var ex = Assert.Throws<ArgumentException>(() =>
                Highlight.Create(HighlightId.New(), UserId.New(), VerseReference.Create(1, 1), -1, 4, HighlightColor.Pink, CreatedAt));

            Assert.Equal("The highlight range is not valid.", ex.Message);
        }

        [Fact]
        public void Create_EndNotAfterStart_Throws()
        {
            var sameOffsets = Assert.Throws<ArgumentException>(() => NewHighlight(4, 4));
            var reversed = Assert.Throws<ArgumentException>(() => NewHighlight(6, 2));

            Assert.Equal("The highlight range is not valid.", sameOffsets.Message);
            Assert.Equal("The highlight range is not valid.", reversed.Message);
        }

        [Fact]
        public void ChangeColor_SetsColor_AndRaisesHighlightUpdated()
        {
            var highlight = NewHighlight();
            highlight.ClearDomainEvents();

            highlight.ChangeColor(HighlightColor.Blue);

            Assert.Equal(HighlightColor.Blue, highlight.Color);
            var evt = Assert.IsType<HighlightUpdated>(Assert.Single(highlight.DomainEvents));
            Assert.Equal(highlight.Id, evt.HighlightId);
        }
    }
}
