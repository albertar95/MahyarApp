using Mahyar.Domain.SharedKernel;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace Mahyar.Persistence.QuranContent
{
    internal sealed class PageNumberConverter : ValueConverter<PageNumber, short>
    {
        public PageNumberConverter()
            : base(model => (short)model.Value, value => PageNumber.Create(value))
        {
        }
    }
}
