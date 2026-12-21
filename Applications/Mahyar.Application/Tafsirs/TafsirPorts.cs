using Mahyar.Domain.QuranContent;
using Mahyar.Domain.SharedKernel;

namespace Mahyar.Application.Tafsirs
{
    public interface ITafsirRepository
    {
        Task<Tafsir?> GetByIdAsync(TafsirId id, CancellationToken cancellationToken);

        /// <summary>True when this source and version of this language was already imported, in any status.</summary>
        Task<bool> ExistsAsync(Language language, string sourceName, string version, CancellationToken cancellationToken);

        void Add(Tafsir tafsir);
    }

    /// <summary>Stores the verse texts of a tafsir. They are written once, with the import.</summary>
    public interface ITafsirVerseStore
    {
        void AddRange(TafsirId id, IReadOnlyList<TafsirTextDto> verses);
    }

    /// <summary>Read side of the tafsirs (ADR-004 point 4). Reader methods only see published tafsirs.</summary>
    public interface ITafsirQueries
    {
        Task<IReadOnlyList<TafsirInfoDto>> ListPublishedAsync(CancellationToken cancellationToken);

        Task<IReadOnlyList<TafsirAdminDto>> ListAllAsync(CancellationToken cancellationToken);

        Task<TafsirInfoDto?> GetPublishedAsync(TafsirId id, CancellationToken cancellationToken);

        Task<TafsirTextDto?> GetVerseTextAsync(TafsirId id, VerseReference reference, CancellationToken cancellationToken);

        Task<IReadOnlyList<TafsirTextDto>> GetSurahTextsAsync(TafsirId id, SurahNumber surah, CancellationToken cancellationToken);
    }
}
