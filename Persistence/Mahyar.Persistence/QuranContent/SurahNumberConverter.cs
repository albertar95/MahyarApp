using Mahyar.Domain.SharedKernel;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace Mahyar.Persistence.QuranContent
{
    /// <summary>SurahNumber (1-114) stored as smallint (ADR-001 point 3).</summary>
    internal sealed class SurahNumberConverter : ValueConverter<SurahNumber, short>
    {
        public SurahNumberConverter()
            : base(model => (short)model.Value, value => SurahNumber.Create(value))
        {
        }
    }
}
