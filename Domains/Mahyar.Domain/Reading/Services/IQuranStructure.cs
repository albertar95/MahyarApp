using Mahyar.Domain.SharedKernel;

namespace Mahyar.Domain.Reading.Services
{
    /// <summary>
    /// Abstraction over the Quran's structure (how many verses each Surah has).
    /// The Domain does not hold this data itself; the Quran Content context or an
    /// infrastructure adapter supplies it.
    /// </summary>
    public interface IQuranStructure
    {
        /// <summary>Returns the number of verses in the given Surah.</summary>
        int VerseCount(SurahNumber surah);
    }
}
