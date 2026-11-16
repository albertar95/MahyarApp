using System.Collections.Generic;

namespace Mahyar.Application.QuranContent
{
    /// <summary>A Surah with its verses (UC-06).</summary>
    public sealed record SurahDetailDto(SurahSummaryDto Surah, IReadOnlyList<VerseDto> Verses);
}
