using Mahyar.Application.Common;

namespace Mahyar.Application.PersonalStudy
{
    /// <summary>Per-user limits, so that one account cannot store without bound.</summary>
    public static class PersonalStudyLimits
    {
        public const int Collections = 100;

        /// <summary>Deleted notes are still stored, so they count too.</summary>
        public const int Notes = 10_000;

        public const int Highlights = 10_000;

        internal static void Ensure(int count, int limit)
        {
            if (count >= limit)
                throw new ConflictException("study.limit_reached", "The limit for this kind of item has been reached.");
        }
    }

    /// <summary>
    /// Paging of the study lists. The cursor is opaque to clients (today it encodes a position), so that the way
    /// of paging can change without breaking API v1.
    /// </summary>
    public static class Paging
    {
        public const int DefaultLimit = 100;

        public const int MaxLimit = 200;

        /// <summary>The number of items to skip and to return.</summary>
        public static (int Skip, int Take) Read(int? limit, string? cursor)
        {
            var take = limit ?? DefaultLimit;
            if (take < 1 || take > MaxLimit)
                throw new ValidationException("common.invalid_paging", $"The limit must be between 1 and {MaxLimit}.");

            if (string.IsNullOrEmpty(cursor))
                return (0, take);

            Span<byte> bytes = stackalloc byte[4];
            if (cursor.Length > 16 || !Convert.TryFromBase64String(cursor, bytes, out var written) || written != 4)
                throw InvalidCursor();

            var skip = BitConverter.ToInt32(bytes);

            return skip >= 0 ? (skip, take) : throw InvalidCursor();
        }

        /// <summary>Builds a page from a query that asked for one item more than the page holds.</summary>
        public static ItemList<T> Page<T>(IReadOnlyList<T> rows, int skip, int take) =>
            rows.Count > take
                ? new ItemList<T>(rows.Take(take).ToList(), Convert.ToBase64String(BitConverter.GetBytes(skip + take)))
                : new ItemList<T>(rows, null);

        private static ValidationException InvalidCursor() => new("common.invalid_paging", "The cursor is not valid.");
    }
}
