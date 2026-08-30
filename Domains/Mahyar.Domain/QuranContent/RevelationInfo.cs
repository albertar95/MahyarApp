using System.Collections.Generic;
using Mahyar.Domain.Common;

namespace Mahyar.Domain.QuranContent
{
    public enum RevelationType
    {
        Meccan = 1,
        Medinan = 2
    }

    /// <summary>
    /// Where and, when known, in what chronological order a Surah was revealed.
    /// </summary>
    public sealed class RevelationInfo : ValueObject
    {
        public RevelationType Type { get; }

        /// <summary>Chronological order of revelation (1-114). Null when not yet catalogued.</summary>
        public int? OrderOfRevelation { get; }

        private RevelationInfo(RevelationType type, int? orderOfRevelation)
        {
            Type = type;
            OrderOfRevelation = orderOfRevelation;
        }

        public static RevelationInfo Create(RevelationType type, int? orderOfRevelation = null)
        {
            return new RevelationInfo(type, orderOfRevelation);
        }

        protected override IEnumerable<object?> GetEqualityComponents()
        {
            yield return Type;
            yield return OrderOfRevelation;
        }
    }
}
