using Mahyar.Domain.SharedKernel;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace Mahyar.Persistence.Converters
{
    internal sealed class EmailConverter : ValueConverter<Email, string>
    {
        public EmailConverter()
            : base(model => model.Value, value => Email.Create(value))
        {
        }
    }
}
