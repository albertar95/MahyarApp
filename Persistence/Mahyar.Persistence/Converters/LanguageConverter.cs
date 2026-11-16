using Mahyar.Domain.SharedKernel;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace Mahyar.Persistence.Converters
{
    internal sealed class LanguageConverter : ValueConverter<Language, string>
    {
        public LanguageConverter()
            : base(model => model.Code, value => Language.Create(value))
        {
        }
    }
}
