using System.Collections.Generic;

namespace Mahyar.Application.QuranContent.Uc05BrowseSurahs
{
    /// <summary>UC-05 Browse Surahs result: the Surah list.</summary>
    public sealed record Uc05BrowseSurahsResult(IReadOnlyList<SurahSummaryDto> Surahs);
}
