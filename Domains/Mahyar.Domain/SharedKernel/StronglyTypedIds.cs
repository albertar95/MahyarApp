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

    public readonly record struct CollectionId(Guid Value)
    {
        public static CollectionId New() => new(Guid.NewGuid());

        public static CollectionId From(Guid value)
        {
            if (value == Guid.Empty)
                throw new ArgumentException("CollectionId cannot be empty.", nameof(value));

            return new CollectionId(value);
        }

        public override string ToString() => Value.ToString();
    }

    public readonly record struct BookmarkId(Guid Value)
    {
        public static BookmarkId New() => new(Guid.NewGuid());

        public static BookmarkId From(Guid value)
        {
            if (value == Guid.Empty)
                throw new ArgumentException("BookmarkId cannot be empty.", nameof(value));

            return new BookmarkId(value);
        }

        public override string ToString() => Value.ToString();
    }

    public readonly record struct NoteId(Guid Value)
    {
        public static NoteId New() => new(Guid.NewGuid());

        public static NoteId From(Guid value)
        {
            if (value == Guid.Empty)
                throw new ArgumentException("NoteId cannot be empty.", nameof(value));

            return new NoteId(value);
        }

        public override string ToString() => Value.ToString();
    }

    public readonly record struct HighlightId(Guid Value)
    {
        public static HighlightId New() => new(Guid.NewGuid());

        public static HighlightId From(Guid value)
        {
            if (value == Guid.Empty)
                throw new ArgumentException("HighlightId cannot be empty.", nameof(value));

            return new HighlightId(value);
        }

        public override string ToString() => Value.ToString();
    }
}
