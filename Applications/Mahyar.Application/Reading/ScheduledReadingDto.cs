using System;

namespace Mahyar.Application.Reading
{
    /// <summary>One scheduled reading slot: the date, and the inclusive verse range to read on it.</summary>
    public sealed record ScheduledReadingDto(DateOnly Date, int FromSurah, int FromVerse, int ToSurah, int ToVerse);
}
