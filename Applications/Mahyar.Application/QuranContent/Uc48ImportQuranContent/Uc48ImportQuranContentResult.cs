using System;

namespace Mahyar.Application.QuranContent.Uc48ImportQuranContent
{
    /// <summary>UC-48 Import Quranic Content: the id of the import record and what was imported.</summary>
    public sealed record Uc48ImportQuranContentResult(Guid ImportId, int SurahCount, int VerseCount, string Checksum);
}
