using Mahyar.Domain.SharedKernel;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace Mahyar.Persistence.Converters
{
    internal sealed class DisplayNameConverter : ValueConverter<DisplayName, string>
    {
        public DisplayNameConverter()
            : base(model => model.Value, value => DisplayName.Create(value))
        {
        }
    }
}
