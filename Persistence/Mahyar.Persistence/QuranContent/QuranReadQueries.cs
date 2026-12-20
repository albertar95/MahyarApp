using Mahyar.Application.QuranContent;
using Mahyar.Domain.QuranContent;
using Mahyar.Domain.SharedKernel;
using Mahyar.Persistence.Translations;
using Microsoft.EntityFrameworkCore;

namespace Mahyar.Persistence.QuranContent
{
    /// <summary>
    /// Read-side implementation of IQuranReadQueries (ADR-004 point 4): no-tracking projections into DTOs.
    /// Value objects are unwrapped and results are ordered in memory (114 Surahs, at most a few hundred
    /// verses per Surah), so the queries do not depend on how a provider orders converted values.
    /// UC-07 also returns the published translations of the verse.
    /// </summary>
    public sealed class QuranReadQueries : IQuranReadQueries
    {
        private readonly MahyarDbContext _context;

        public QuranReadQueries(MahyarDbContext context)
        {
            _context = context;
        }

        public async Task<IReadOnlyList<SurahSummaryDto>> ListSurahsAsync(CancellationToken cancellationToken)
        {
            var rows = await _context.Surahs
                .AsNoTracking()
                .Select(surah => new
                {
                    surah.Id,
                    surah.ArabicName,
                    surah.TransliteratedName,
                    surah.EnglishMeaning,
                    RevelationType = surah.Revelation.Type,
                    surah.Revelation.OrderOfRevelation,
                    VerseCount = surah.Verses.Count()
                })
                .ToListAsync(cancellationToken);

            return rows
                .OrderBy(row => row.Id.Value)
                .Select(row => new SurahSummaryDto(
                    row.Id.Value,
                    row.ArabicName,
                    row.TransliteratedName,
                    row.EnglishMeaning,
                    row.RevelationType.ToString(),
                    row.OrderOfRevelation,
                    row.VerseCount))
                .ToList();
        }

        public async Task<SurahDetailDto?> GetSurahAsync(SurahNumber number, CancellationToken cancellationToken)
        {
            var surah = await _context.Surahs
                .AsNoTracking()
                .Where(s => s.Id == number)
                .Select(s => new
                {
                    s.Id,
                    s.ArabicName,
                    s.TransliteratedName,
                    s.EnglishMeaning,
                    RevelationType = s.Revelation.Type,
                    s.Revelation.OrderOfRevelation
                })
                .FirstOrDefaultAsync(cancellationToken);

            if (surah is null)
                return null;

            var verseRows = await _context.Surahs
                .AsNoTracking()
                .Where(s => s.Id == number)
                .SelectMany(s => s.Verses)
                .Select(v => new { v.Id, v.ArabicText, v.Juz, v.Hizb, v.Page, v.Ruku })
                .ToListAsync(cancellationToken);

            var verses = verseRows
                .OrderBy(row => row.Id.Verse.Value)
                .Select(row => new VerseDto(
                    row.Id.Surah.Value,
                    row.Id.Verse.Value,
                    row.ArabicText,
                    row.Juz.Value,
                    row.Hizb.Value,
                    row.Page.Value,
                    row.Ruku.Value))
                .ToList();

            var summary = new SurahSummaryDto(
                surah.Id.Value,
                surah.ArabicName,
                surah.TransliteratedName,
                surah.EnglishMeaning,
                surah.RevelationType.ToString(),
                surah.OrderOfRevelation,
                verses.Count);

            return new SurahDetailDto(summary, verses);
        }

        public async Task<VerseDetailDto?> GetVerseAsync(VerseReference reference, CancellationToken cancellationToken)
        {
            var verse = await _context.Set<Verse>()
                .AsNoTracking()
                .Where(v => v.Id == reference)
                .Select(v => new { v.Id, v.ArabicText, v.Juz, v.Hizb, v.Page, v.Ruku })
                .FirstOrDefaultAsync(cancellationToken);

            if (verse is null)
                return null;

            var surahNumber = reference.Surah;
            var names = await _context.Surahs
                .AsNoTracking()
                .Where(s => s.Id == surahNumber)
                .Select(s => new { s.ArabicName, s.TransliteratedName })
                .FirstOrDefaultAsync(cancellationToken);

            if (names is null)
                return null;

            var verseDto = new VerseDto(
                verse.Id.Surah.Value,
                verse.Id.Verse.Value,
                verse.ArabicText,
                verse.Juz.Value,
                verse.Hizb.Value,
                verse.Page.Value,
                verse.Ruku.Value);

            // every published translation of this verse (UC-07)
            var surahColumn = (short)reference.Surah.Value;
            var verseColumn = (short)reference.Verse.Value;
            var published = await _context.Set<Translation>().AsNoTracking()
                .Where(t => t.Status == TranslationStatus.Published)
                .ToListAsync(cancellationToken);
            var publishedIds = published.Select(t => t.Id).ToList();
            var texts = publishedIds.Count == 0
                ? new Dictionary<TranslationId, (string Text, string? Footnotes)>()
                : await _context.Set<TranslationVerseRow>().AsNoTracking()
                    .Where(r => publishedIds.Contains(r.TranslationId) && r.Surah == surahColumn && r.Verse == verseColumn)
                    .ToDictionaryAsync(r => r.TranslationId, r => (r.Text, r.Footnotes), cancellationToken);
            var translations = published
                .Where(t => texts.ContainsKey(t.Id))
                .OrderBy(t => t.Language.Code).ThenBy(t => t.Name)
                .Select(t => new TranslationDto(
                    t.Id.Value, t.Language.Code, t.Publisher, texts[t.Id].Text,
                    t.Name, t.SourceName, t.SourceUrl, t.Version, texts[t.Id].Footnotes))
                .ToList();

            return new VerseDetailDto(verseDto, names.ArabicName, names.TransliteratedName, translations);
        }
    }
}
