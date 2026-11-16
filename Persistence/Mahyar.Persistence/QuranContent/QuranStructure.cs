using Mahyar.Domain.Reading.Services;
using Mahyar.Domain.SharedKernel;
using Microsoft.EntityFrameworkCore;

namespace Mahyar.Persistence.QuranContent
{
    /// <summary>
    /// IQuranStructure from the stored Surah and Verse data. On the first call it loads all verse counts
    /// with one synchronous query and then serves them from memory for the lifetime of this (scoped) instance.
    /// An unknown Surah has 0 verses.
    /// </summary>
    public sealed class QuranStructure : IQuranStructure
    {
        private readonly MahyarDbContext _context;
        private Dictionary<int, int>? _verseCounts;

        public QuranStructure(MahyarDbContext context)
        {
            _context = context;
        }

        public int VerseCount(SurahNumber surah)
        {
            _verseCounts ??= LoadVerseCounts();

            return _verseCounts.TryGetValue(surah.Value, out var count) ? count : 0;
        }

        private Dictionary<int, int> LoadVerseCounts()
        {
            var rows = _context.Surahs
                .AsNoTracking()
                .Select(surah => new { surah.Id, Count = surah.Verses.Count() })
                .ToList();

            return rows.ToDictionary(row => row.Id.Value, row => row.Count);
        }
    }
}
