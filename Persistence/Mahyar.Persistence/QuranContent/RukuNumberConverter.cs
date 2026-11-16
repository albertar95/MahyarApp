using Mahyar.Domain.SharedKernel;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace Mahyar.Persistence.QuranContent
{
    internal sealed class RukuNumberConverter : ValueConverter<RukuNumber, short>
    {
        public RukuNumberConverter()
            : base(model => (short)model.Value, value => RukuNumber.Create(value))
        {
        }
    }
}
