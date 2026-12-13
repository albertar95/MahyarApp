using Mahyar.Domain.SharedKernel;

namespace Mahyar.Application.Identity.PersonalData
{
    /// <summary>
    /// The personal data one bounded context holds about a user. Every context that stores user data registers one,
    /// so that UC-55 exports it and UC-56 deletes it.
    /// </summary>
    public interface IPersonalDataSection
    {
        /// <summary>Name of the JSON file in the export package, without extension.</summary>
        string Name { get; }

        /// <summary>The user's data as a serialisable object. It must never contain secrets or canonical content text.</summary>
        Task<object> CollectAsync(UserId userId, CancellationToken cancellationToken);

        /// <summary>Removes the user's data and saves. Safe to repeat.</summary>
        Task DeleteAsync(UserId userId, CancellationToken cancellationToken);
    }
}
