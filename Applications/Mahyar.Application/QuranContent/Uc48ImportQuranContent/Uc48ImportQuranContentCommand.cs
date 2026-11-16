using System.Collections.Generic;
using Mahyar.Domain.QuranContent.Services;

namespace Mahyar.Application.QuranContent.Uc48ImportQuranContent
{
    /// <summary>UC-48 Import Quranic Content: the dataset as received from the caller.</summary>
    public sealed record Uc48ImportQuranContentCommand(string Source, string Version, IReadOnlyList<SurahImportData> Surahs);
}
