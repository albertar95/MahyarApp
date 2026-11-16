using Mahyar.Domain.SharedKernel;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace Mahyar.Persistence.QuranContent
{
    internal sealed class HizbNumberConverter : ValueConverter<HizbNumber, short>
    {
        public HizbNumberConverter()
            : base(model => (short)model.Value, value => HizbNumber.Create(value))
        {
        }
    }
}
