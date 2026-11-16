using Mahyar.Application.QuranContent;
using Mahyar.Domain.QuranContent;
using Mahyar.Domain.SharedKernel;
using Microsoft.EntityFrameworkCore;

namespace Mahyar.Persistence.QuranContent
{
    /// <summary>
    /// EF Core implementation of ISurahRepository. Used by the content import (UC-48) to check that a
    /// Surah is not already stored and to add a new Surah aggregate; saving is done by the unit of work.
    /// </summary>
    public sealed class SurahRepository : ISurahRepository
    {
        private readonly MahyarDbContext _context;

        public SurahRepository(MahyarDbContext context)
        {
            _context = context;
        }

        public Task<bool> ExistsAsync(SurahNumber number, CancellationToken cancellationToken)
        {
            return _context.Surahs.AnyAsync(surah => surah.Id == number, cancellationToken);
        }

        public void Add(Surah surah)
        {
            _context.Surahs.Add(surah);
        }
    }
}
