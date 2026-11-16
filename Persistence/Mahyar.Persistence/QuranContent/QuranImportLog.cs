using Mahyar.Application.QuranContent;

namespace Mahyar.Persistence.QuranContent
{
    /// <summary>
    /// EF Core implementation of IQuranImportLog: records source, version and checksum of an import
    /// (ADR-001 point 9). Saving is done by the unit of work.
    /// </summary>
    public sealed class QuranImportLog : IQuranImportLog
    {
        private readonly MahyarDbContext _context;

        public QuranImportLog(MahyarDbContext context)
        {
            _context = context;
        }

        public void Add(QuranImportRecord record)
        {
            _context.QuranImportRecords.Add(record);
        }
    }
}
