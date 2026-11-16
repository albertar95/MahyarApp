using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Mahyar.Application.Common;
using Mahyar.Domain.QuranContent.Services;
using Mahyar.Domain.SharedKernel;

namespace Mahyar.Application.QuranContent.Uc48ImportQuranContent
{
    /// <summary>
    /// UC-48 Import Quranic Content. Orchestration only; the Surah rules stay in the Domain (QuranImportService).
    /// The import is reproducible (checksum over the dataset) and auditable (QuranImportRecord).
    /// Existing canonical content is never overwritten.
    /// </summary>
    public sealed class Uc48ImportQuranContentHandler : ICommandHandler<Uc48ImportQuranContentCommand, Uc48ImportQuranContentResult>
    {
        private readonly ISurahRepository _surahs;
        private readonly IQuranImportLog _importLog;
        private readonly IUnitOfWork _unitOfWork;
        private readonly QuranImportService _importService;
        private readonly TimeProvider _timeProvider;

        public Uc48ImportQuranContentHandler(
            ISurahRepository surahs,
            IQuranImportLog importLog,
            IUnitOfWork unitOfWork,
            QuranImportService importService,
            TimeProvider timeProvider)
        {
            _surahs = surahs;
            _importLog = importLog;
            _unitOfWork = unitOfWork;
            _importService = importService;
            _timeProvider = timeProvider;
        }

        public async Task<Uc48ImportQuranContentResult> HandleAsync(Uc48ImportQuranContentCommand command, CancellationToken cancellationToken)
        {
            // (1) source and version are required
            if (string.IsNullOrWhiteSpace(command.Source) || string.IsNullOrWhiteSpace(command.Version))
                throw new ValidationException("content.source_required", "Source and version are required.");

            // (2) the dataset must contain at least one surah
            var entries = command.Surahs ?? Array.Empty<SurahImportData>();
            if (entries.Count == 0)
                throw new ValidationException("content.empty_dataset", "The dataset contains no surahs.");

            // (3) each surah number may appear only once
            if (entries.GroupBy(entry => entry.Number).Any(group => group.Count() > 1))
                throw new ValidationException("content.duplicate_surah", "The dataset contains a surah twice.");

            // (4) no surah of the dataset may already exist
            foreach (var entry in entries)
            {
                if (await _surahs.ExistsAsync(SurahNumber.Create(entry.Number), cancellationToken))
                    throw new ConflictException("content.already_imported", "Some surahs already exist; use the correction process instead.");
            }

            // Entries are processed in Number order so the checksum and the add order are deterministic.
            var ordered = entries.OrderBy(entry => entry.Number).ToList();

            // (5) build every surah first; if any build throws, nothing has been added yet
            var built = ordered.Select(entry => _importService.CreateSurah(entry)).ToList();

            // (6) checksum over the dataset, entries by Number, verses by VerseNumber
            var checksum = ComputeChecksum(ordered);
            var verseCount = built.Sum(surah => surah.NumberOfVerses);

            // (7) add the surahs and the audit record
            foreach (var surah in built)
                _surahs.Add(surah);

            var importId = Guid.NewGuid();
            _importLog.Add(new QuranImportRecord(
                importId,
                command.Source,
                command.Version,
                checksum,
                built.Count,
                verseCount,
                _timeProvider.GetUtcNow().UtcDateTime));

            // (8) one save for the whole import
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            // (9) result
            return new Uc48ImportQuranContentResult(importId, built.Count, verseCount, checksum);
        }

        private static string ComputeChecksum(IEnumerable<SurahImportData> orderedSurahs)
        {
            var text = new StringBuilder();

            foreach (var surah in orderedSurahs)
            {
                foreach (var verse in surah.Verses.OrderBy(verse => verse.VerseNumber))
                    text.Append($"{surah.Number}|{verse.VerseNumber}|{verse.ArabicText}\n");
            }

            var hash = SHA256.HashData(Encoding.UTF8.GetBytes(text.ToString()));
            return Convert.ToHexString(hash).ToLowerInvariant();
        }
    }
}
