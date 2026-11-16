using System.Threading;
using System.Threading.Tasks;
using Mahyar.Domain.QuranContent;
using Mahyar.Domain.SharedKernel;

namespace Mahyar.Application.QuranContent
{
    /// <summary>Port: checks for and stores Surah aggregates during the UC-48 content import.</summary>
    public interface ISurahRepository
    {
        Task<bool> ExistsAsync(SurahNumber number, CancellationToken cancellationToken);

        void Add(Surah surah);
    }
}
