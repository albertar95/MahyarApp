using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Mahyar.Domain.Common
{
    public abstract class ValueObject
    {
        protected abstract IEnumerable<object?> GetEqualityComponents();

        public override bool Equals(object? obj)
        {
            if (obj is null || obj.GetType() != GetType())
                return false;

            var other = (ValueObject)obj;

            return GetEqualityComponents()
                .SequenceEqual(other.GetEqualityComponents());
        }

        public override int GetHashCode()
        {
            return GetEqualityComponents()
                .Aggregate(
                    0,
                    (current, obj) =>
                        HashCode.Combine(current, obj));
        }

        public static bool operator ==(
            ValueObject? left,
            ValueObject? right)
        {
            return Equals(left, right);
        }

        public static bool operator !=(
            ValueObject? left,
            ValueObject? right)
        {
            return !Equals(left, right);
        }
    }
}
