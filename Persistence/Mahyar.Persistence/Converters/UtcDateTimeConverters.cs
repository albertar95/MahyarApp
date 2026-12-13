using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace Mahyar.Persistence.Converters
{
    /// <summary>Writes the value unchanged and reads it back as DateTimeKind.Utc (F42).</summary>
    internal sealed class UtcDateTimeConverter : ValueConverter<DateTime, DateTime>
    {
        public UtcDateTimeConverter()
            : base(value => value, value => DateTime.SpecifyKind(value, DateTimeKind.Utc))
        {
        }
    }

    /// <summary>Nullable variant of UtcDateTimeConverter: null stays null.</summary>
    internal sealed class NullableUtcDateTimeConverter : ValueConverter<DateTime?, DateTime?>
    {
        public NullableUtcDateTimeConverter()
            : base(
                value => value,
                value => value.HasValue ? DateTime.SpecifyKind(value.Value, DateTimeKind.Utc) : (DateTime?)null)
        {
        }
    }
}
