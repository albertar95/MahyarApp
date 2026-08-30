using System;
using System.Collections.Generic;
using Mahyar.Domain.Common;

namespace Mahyar.Domain.SharedKernel
{
    /// <summary>
    /// An IANA time zone identifier (e.g. "Asia/Tehran", "Europe/London").
    /// Named "TimeZoneId" rather than "TimeZone" to avoid clashing with System.TimeZone.
    /// </summary>
    public sealed class TimeZoneId : ValueObject
    {
        public string Value { get; }

        private TimeZoneId(string value)
        {
            Value = value;
        }

        public static TimeZoneId Create(string value)
        {
            if (string.IsNullOrWhiteSpace(value))
                throw new ArgumentException("Time zone cannot be empty.", nameof(value));

            try
            {
                // Validates the identifier is recognizable by the runtime's tz database.
                TimeZoneInfo.FindSystemTimeZoneById(value);
            }
            catch (TimeZoneNotFoundException)
            {
                throw new ArgumentException($"'{value}' is not a recognized time zone.", nameof(value));
            }
            catch (InvalidTimeZoneException)
            {
                throw new ArgumentException($"'{value}' is not a valid time zone.", nameof(value));
            }

            return new TimeZoneId(value);
        }

        protected override IEnumerable<object?> GetEqualityComponents()
        {
            yield return Value;
        }

        public override string ToString() => Value;
    }
}
