using System;

namespace Mahyar.Domain.SharedKernel
{
    // These are plain Guid-based identity wrappers rather than ValueObject subclasses:
    // they carry no business invariants beyond "not empty", so a record struct already
    // gives us correct value equality with less ceremony. ValueObject (in Common) is
    // reserved for value objects that carry real domain rules (SurahNumber, Email, ...).

    public readonly record struct UserId(Guid Value)
    {
        public static UserId New() => new(Guid.NewGuid());

        public static UserId From(Guid value)
        {
            if (value == Guid.Empty)
                throw new ArgumentException("UserId cannot be empty.", nameof(value));

            return new UserId(value);
        }

        public override string ToString() => Value.ToString();
    }

    public readonly record struct ReadingPlanId(Guid Value)
    {
        public static ReadingPlanId New() => new(Guid.NewGuid());

        public static ReadingPlanId From(Guid value)
        {
            if (value == Guid.Empty)
                throw new ArgumentException("ReadingPlanId cannot be empty.", nameof(value));

            return new ReadingPlanId(value);
        }

        public override string ToString() => Value.ToString();
    }

    public readonly record struct ReadingSessionId(Guid Value)
    {
        public static ReadingSessionId New() => new(Guid.NewGuid());

        public static ReadingSessionId From(Guid value)
        {
            if (value == Guid.Empty)
                throw new ArgumentException("ReadingSessionId cannot be empty.", nameof(value));

            return new ReadingSessionId(value);
        }

        public override string ToString() => Value.ToString();
    }
}
