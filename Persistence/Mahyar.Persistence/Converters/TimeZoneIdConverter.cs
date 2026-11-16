using Mahyar.Domain.SharedKernel;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace Mahyar.Persistence.Converters
{
    internal sealed class TimeZoneIdConverter : ValueConverter<TimeZoneId, string>
    {
        public TimeZoneIdConverter()
            : base(model => model.Value, value => TimeZoneId.Create(value))
        {
        }
    }
}
