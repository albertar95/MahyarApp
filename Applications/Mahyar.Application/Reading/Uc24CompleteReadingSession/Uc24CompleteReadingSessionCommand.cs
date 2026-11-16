using System;

namespace Mahyar.Application.Reading.Uc24CompleteReadingSession
{
    /// <summary>UC-24 Complete Reading Session: input as received from the caller (raw values). Surah and Verse are the last position read.</summary>
    public sealed record Uc24CompleteReadingSessionCommand(Guid UserId, Guid SessionId, int Surah, int Verse);
}
