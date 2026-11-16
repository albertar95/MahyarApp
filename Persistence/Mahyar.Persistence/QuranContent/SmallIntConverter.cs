using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace Mahyar.Persistence.QuranContent
{
    /// <summary>int stored as smallint; used for RevelationInfo.OrderOfRevelation (int?, 1-114).</summary>
    internal sealed class SmallIntConverter : ValueConverter<int, short>
    {
        public SmallIntConverter()
            : base(model => (short)model, value => (int)value)
        {
        }
    }
}
