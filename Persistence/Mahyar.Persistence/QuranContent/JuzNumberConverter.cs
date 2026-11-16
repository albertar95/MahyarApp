using Mahyar.Domain.SharedKernel;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace Mahyar.Persistence.QuranContent
{
    internal sealed class JuzNumberConverter : ValueConverter<JuzNumber, short>
    {
        public JuzNumberConverter()
            : base(model => (short)model.Value, value => JuzNumber.Create(value))
        {
        }
    }
}
