using System;

namespace Mahyar.Application.QuranContent
{
    /// <summary>Audit record of one canonical content import (UC-48). It is the audit trail; no domain event is raised.</summary>
    public sealed record QuranImportRecord(Guid Id, string Source, string Version, string Checksum, int SurahCount, int VerseCount, DateTime ImportedAtUtc);
}
