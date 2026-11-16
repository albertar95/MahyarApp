using Mahyar.Domain.SharedKernel;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace Mahyar.Persistence.Converters
{
    internal sealed class UserIdConverter : ValueConverter<UserId, Guid>
    {
        public UserIdConverter()
            : base(model => model.Value, value => new UserId(value))
        {
        }
    }
}
