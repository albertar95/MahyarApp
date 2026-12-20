using Mahyar.Domain.QuranContent;
using Mahyar.Domain.SharedKernel;

namespace Mahyar.Application.Translations
{
    public interface ITranslationRepository
    {
        Task<Translation?> GetByIdAsync(TranslationId id, CancellationToken cancellationToken);

        /// <summary>True when this source and version of this language was already imported, in any status.</summary>
        Task<bool> ExistsAsync(Language language, string sourceName, string version, CancellationToken cancellationToken);

        void Add(Translation translation);
    }

    /// <summary>Stores the verse texts of a translation. They are written once, with the import.</summary>
    public interface ITranslationVerseStore
    {
        void AddRange(TranslationId id, IReadOnlyList<TranslationTextDto> verses);
    }

    /// <summary>Read side of the translations (ADR-004 point 4). Reader methods only see published translations.</summary>
    public interface ITranslationQueries
    {
        Task<IReadOnlyList<TranslationInfoDto>> ListPublishedAsync(CancellationToken cancellationToken);

        Task<IReadOnlyList<TranslationAdminDto>> ListAllAsync(CancellationToken cancellationToken);

        Task<TranslationInfoDto?> GetPublishedAsync(TranslationId id, CancellationToken cancellationToken);

        Task<TranslationTextDto?> GetVerseTextAsync(TranslationId id, VerseReference reference, CancellationToken cancellationToken);

        Task<IReadOnlyList<TranslationTextDto>> GetSurahTextsAsync(TranslationId id, SurahNumber surah, CancellationToken cancellationToken);
    }
}
