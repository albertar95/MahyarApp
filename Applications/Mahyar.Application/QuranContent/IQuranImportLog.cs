namespace Mahyar.Application.QuranContent
{
    /// <summary>Port: stores the audit record of each content import (UC-48).</summary>
    public interface IQuranImportLog
    {
        void Add(QuranImportRecord record);
    }
}
